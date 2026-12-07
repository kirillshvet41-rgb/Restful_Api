using Restful_API.Common;
using Restful_API.DTOs;

namespace Restful_API.Services
{
    public interface IReservationService
    {
        Task<ServiceResult<ReservationResponseDto>> ReserveSlotAsync(ReserveSlotRequestDto request);
        Task<ServiceResult<ReservationResponseDto>> ConfirmReservationAsync(string reservationId);
        Task<ServiceResult<ReservationResponseDto>> CompleteReservationAsync(string reservationId, CompleteReservationRequestDto request);
        Task<decimal> CalculateTotalRevenueAsync(DateTime fromDate, DateTime toDate);
        Task<int> CountCompletedReservationsByClientAsync(string clientId);
        Task<decimal> GetAverageReservationCostAsync();
    }
}