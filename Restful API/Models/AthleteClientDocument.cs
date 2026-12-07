using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace Restful_API.Models
{
    public class AthleteClientDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal? AccountBalance { get; set; }
        public DateTime? RegistrationDate { get; set; }
    }
}
