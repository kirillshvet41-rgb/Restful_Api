using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace Restful_API.Models
{
    public class CourtReservationDocument
    {
        public enum Status
        {
            Reserved,
            Confirmed,
            Completed
        }
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }
        [BsonRepresentation(BsonType.ObjectId)]
        public string? SportCourtId { get; set; }
        [BsonRepresentation(BsonType.ObjectId)]
        public string? AthleteClientId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? StartTime { get; set; }
        public int? DurationMinute { get; set; }
        public bool? NeedsLights { get; set; }
        public int? RentedRockets { get; set; }
        public int? RentedBalls { get; set; }
        public decimal? TotalCost { get; set; }
        public decimal? DepositCost { get; set; }
        public decimal? DamageFine { get; set; }
        public Status? ReservationStatus { get; set; }
    }
}
