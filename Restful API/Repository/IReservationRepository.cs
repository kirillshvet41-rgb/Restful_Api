using Restful_API.Models;

namespace Restful_API.Repository
{
    public interface IReservationRepository : IRepository<CourtReservationDocument>
    {
        Task<List<CourtReservationDocument>> GetByCourtAndPeriodAsync(string courtId, DateTime startTime, DateTime endTime);
    }
}
