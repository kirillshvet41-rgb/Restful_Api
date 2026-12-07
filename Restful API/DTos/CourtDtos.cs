using Restful_API.Models;

namespace Restful_API.DTOs
{
    public class CreateCourtDto
    {
        public string Name { get; set; } = string.Empty;
        public SportCourtDocument.SurfaceType Surface { get; set; }
        public SportCourtDocument.CourtsStatus Status { get; set; } = SportCourtDocument.CourtsStatus.Active;
        public decimal PriceForHour { get; set; }
    }

    public class UpdateCourtDto
    {
        public string? Name { get; set; }
        public SportCourtDocument.SurfaceType? Surface { get; set; }
        public SportCourtDocument.CourtsStatus? Status { get; set; }
        public decimal? PriceForHour { get; set; }
    }

    public class CourtResponseDto
    {
        public string? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public SportCourtDocument.SurfaceType? Surface { get; set; }
        public SportCourtDocument.CourtsStatus? Status { get; set; }
        public decimal? PriceForHour { get; set; }
    }
}