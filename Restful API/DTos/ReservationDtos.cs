using Restful_API.Models;

namespace Restful_API.DTOs
{
    public class ReserveSlotRequestDto
    {
        public string SportCourtId { get; set; } = string.Empty;
        public string AthleteClientId { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public int DurationMinute { get; set; }
        public bool NeedsLights { get; set; }
        public int RentedRockets { get; set; }
        public int RentedBalls { get; set; }
    }

    public class CompleteReservationRequestDto
    {
        public decimal DamageFine { get; set; }
    }

    public class ReservationResponseDto
    {
        public string? Id { get; set; }
        public string? SportCourtId { get; set; }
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
        public CourtReservationDocument.Status? ReservationStatus { get; set; }
    }
}