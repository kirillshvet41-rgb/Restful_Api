using Restful_API.Models;

namespace Restful_API.DTOs
{
    public class CreateClientDto
    {
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal AccountBalance { get; set; }
    }

    public class UpdateClientDto
    {
        public string? FullName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public decimal? AccountBalance { get; set; }
    }

    public class ClientResponseDto
    {
        public string? Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal AccountBalance { get; set; }
        public DateTime? RegistrationDate { get; set; }
    }
}