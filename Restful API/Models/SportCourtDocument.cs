using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace Restful_API.Models
{
    public class SportCourtDocument
    {
        public enum SurfaceType
        {
            Clay,
            Hard,
            Grass
        }
        public enum CourtsStatus
        {
            Active,
            Maintenance,
            Closed
        }
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public SurfaceType? Surface { get; set; }
        public CourtsStatus? Status { get; set; }
        public decimal? PriceForHour { get; set; }
    }
}
