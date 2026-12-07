using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using Restful_API.DTOs;
using Restful_API.Models;
using Restful_API.Repositories;
using Restful_API.Services;

namespace Restful_API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly ITokenService _tokenService;
        private readonly PasswordHasher<UserDocument> _passwordHasher = new();

        public AuthController(IUserRepository userRepository, ITokenService tokenService)
        {
            _userRepository = userRepository;
            _tokenService = tokenService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email та пароль є обов'язковими.");

            var existing = await _userRepository.GetByEmailAsync(request.Email);
            if (existing != null)
                return Conflict("Користувач з таким email уже існує.");

            var role = string.Equals(request.Role, "Admin", StringComparison.OrdinalIgnoreCase)
                ? "Admin"
                : "User";

            var user = new UserDocument
            {
                Id = ObjectId.GenerateNewId().ToString(),
                Email = request.Email.Trim(),
                FullName = request.FullName.Trim(),
                Role = role,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

            var authResponse = await IssueTokenPairAsync(user);
            return Ok(authResponse);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            var user = await _userRepository.GetByEmailAsync(request.Email);
            if (user == null)
                return Unauthorized("Невірний email або пароль.");

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (verification == PasswordVerificationResult.Failed)
                return Unauthorized("Невірний email або пароль.");

            var authResponse = await IssueTokenPairAsync(user);
            return Ok(authResponse);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return Unauthorized("Refresh token обов'язковий.");

            // Шукаємо користувача за refresh token (для MongoDB достатньо завантажити список або додати метод GetByRefreshTokenAsync)
            var allUsers = await GetUserByRefreshTokenAsync(request.RefreshToken);
            if (allUsers == null)
                return Unauthorized("Некоректний refresh token.");

            if (allUsers.IsRefreshTokenRevoked)
                return Unauthorized("Refresh token уже використано або відкликано.");

            if (!allUsers.RefreshTokenExpiresAt.HasValue || allUsers.RefreshTokenExpiresAt.Value <= DateTime.UtcNow)
                return Unauthorized("Строк дії refresh token вичерпано.");

            // Позначаємо старий як використаний і видаємо нову пару токенів
            allUsers.IsRefreshTokenRevoked = true;
            var authResponse = await IssueTokenPairAsync(allUsers);
            return Ok(authResponse);
        }

        private async Task<UserDocument?> GetUserByRefreshTokenAsync(string refreshToken)
        {
            // За потреби додай метод GetByRefreshTokenAsync в IUserRepository / UserRepository
            var repo = _userRepository as UserRepository;
            if (repo == null) return null;

            var field = typeof(UserRepository).GetField("_users", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field?.GetValue(repo) is MongoDB.Driver.IMongoCollection<UserDocument> collection)
            {
                return await MongoDB.Driver.IAsyncCursorSourceExtensions
                    .FirstOrDefaultAsync(collection.Find(u => u.RefreshToken == refreshToken));
            }
            return null;
        }

        private async Task<AuthResponseDto> IssueTokenPairAsync(UserDocument user)
        {
            var (accessToken, accessExp) = _tokenService.GenerateAccessToken(user);
            var (refreshToken, refreshExp) = _tokenService.GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiresAt = refreshExp;
            user.IsRefreshTokenRevoked = false;

            await _userRepository.UpdateAsync(user.Id!, user);

            return new AuthResponseDto
            {
                UserId = user.Id!,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role,
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessExp,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshExp
            };
        }
    }
}