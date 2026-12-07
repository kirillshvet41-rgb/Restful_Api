using Restful_API.Models;

namespace Restful_API.Services
{
    public interface ITokenService
    {
        (string Token, DateTime ExpiresAt) GenerateAccessToken(UserDocument user);
        (string Token, DateTime ExpiresAt) GenerateRefreshToken();
    }
}