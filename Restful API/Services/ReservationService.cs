using AutoMapper;
using MongoDB.Bson;
using Restful_API.Common;
using Restful_API.DTOs;
using Restful_API.Models;
using Restful_API.Repositories;
using Restful_API.Repository;

namespace Restful_API.Services
{
    public class ReservationService : IReservationService
    {
        private readonly IReservationRepository _reservationRepository;
        private readonly ICourtRepository _courtRepository;
        private readonly IClientRepository _clientRepository;
        private readonly IMapper _mapper;

        private const decimal EveningLightingFee = 150m;
        private const decimal RacketRentalFee = 80m;
        private const decimal BallRentalFee = 50m;
        private const decimal BaseDepositFee = 500m;
        private const int PaymentWindowMinutes = 15;

        public ReservationService(
            IReservationRepository reservationRepository,
            ICourtRepository courtRepository,
            IClientRepository clientRepository,
            IMapper mapper)
        {
            _reservationRepository = reservationRepository ?? throw new ArgumentNullException(nameof(reservationRepository));
            _courtRepository = courtRepository ?? throw new ArgumentNullException(nameof(courtRepository));
            _clientRepository = clientRepository ?? throw new ArgumentNullException(nameof(clientRepository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ServiceResult<ReservationResponseDto>> ReserveSlotAsync(ReserveSlotRequestDto request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (!ObjectId.TryParse(request.SportCourtId, out _) || !ObjectId.TryParse(request.AthleteClientId, out _))
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Некоректний формат ідентифікатора корту або клієнта.");

            if (request.DurationMinute <= 0 || request.DurationMinute % 30 != 0)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Тривалість слота має бути додатньою та кратною 30 хвилинам.");

            if (request.StartTime <= DateTime.UtcNow)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Час початку бронювання має бути в майбутньому.");

            if (request.RentedRockets < 0 || request.RentedBalls < 0)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Кількість орендованого інвентарю не може бути від'ємною.");

            var court = await _courtRepository.GetByIdAsync(request.SportCourtId);
            if (court == null)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.NotFound, $"Корт з ID '{request.SportCourtId}' не знайдено.");

            var client = await _clientRepository.GetByIdAsync(request.AthleteClientId);
            if (client == null)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.NotFound, $"Клієнта з ID '{request.AthleteClientId}' не знайдено.");

            if (court.Status != SportCourtDocument.CourtsStatus.Active)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Conflict, $"Корт '{court.Name}' недоступний для бронювання (поточний статус: {court.Status}).");

            var endTime = request.StartTime.AddMinutes(request.DurationMinute);
            var existingReservations = await _reservationRepository.GetByCourtAndPeriodAsync(
                request.SportCourtId, request.StartTime, endTime);

            bool hasOverlap = existingReservations.Any(r =>
            {
                if (!r.StartTime.HasValue || !r.DurationMinute.HasValue)
                    return false;
                var rStart = r.StartTime.Value;
                var rEnd = rStart.AddMinutes(r.DurationMinute.Value);
                return rStart < endTime && rEnd > request.StartTime;
            });

            if (hasOverlap)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Conflict, "Обраний часовий слот уже зайнятий іншим бронюванням.");

            decimal hourlyPrice = court.PriceForHour ?? 0m;
            decimal courtCost = hourlyPrice * (request.DurationMinute / 60m);
            decimal lightingCost = request.NeedsLights ? EveningLightingFee : 0m;
            decimal equipmentCost = (request.RentedRockets * RacketRentalFee) + (request.RentedBalls * BallRentalFee);
            decimal totalCost = courtCost + lightingCost + equipmentCost;
            decimal depositCost = (request.RentedRockets + request.RentedBalls) > 0 ? BaseDepositFee : 0m;

            var reservation = _mapper.Map<CourtReservationDocument>(request);
            reservation.Id = null;
            reservation.CreatedAt = DateTime.UtcNow;
            reservation.TotalCost = totalCost;
            reservation.DepositCost = depositCost;
            reservation.DamageFine = 0m;
            reservation.ReservationStatus = CourtReservationDocument.Status.Reserved;

            await _reservationRepository.CreateAsync(reservation);
            return ServiceResult<ReservationResponseDto>.Success(_mapper.Map<ReservationResponseDto>(reservation));
        }

        public async Task<ServiceResult<ReservationResponseDto>> ConfirmReservationAsync(string reservationId)
        {
            if (string.IsNullOrWhiteSpace(reservationId) || !ObjectId.TryParse(reservationId, out _))
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Некоректний формат ідентифікатора бронювання.");

            var reservation = await _reservationRepository.GetByIdAsync(reservationId);
            if (reservation == null)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.NotFound, $"Бронювання з ID '{reservationId}' не знайдено.");

            if (reservation.ReservationStatus != CourtReservationDocument.Status.Reserved)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Conflict, $"Підтвердити можна лише бронювання у статусі Reserved (поточний статус: {reservation.ReservationStatus}).");

            var createdAt = reservation.CreatedAt ?? DateTime.UtcNow;
            if (DateTime.UtcNow > createdAt.AddMinutes(PaymentWindowMinutes))
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Conflict, $"Час на підтвердження та оплату ({PaymentWindowMinutes} хв) вичерпано.");

            if (string.IsNullOrWhiteSpace(reservation.AthleteClientId))
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "У бронюванні відсутній ідентифікатор клієнта.");

            var client = await _clientRepository.GetByIdAsync(reservation.AthleteClientId);
            if (client == null)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.NotFound, "Клієнта, пов'язаного з бронюванням, не знайдено.");

            decimal requiredAmount = (reservation.TotalCost ?? 0m) + (reservation.DepositCost ?? 0m);
            decimal currentBalance = client.AccountBalance ?? 0m;

            if (currentBalance < requiredAmount)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Conflict, $"Недостатньо коштів на балансі клієнта. Потрібно: {requiredAmount}, доступно: {currentBalance}.");

            client.AccountBalance = currentBalance - requiredAmount;
            reservation.ReservationStatus = CourtReservationDocument.Status.Confirmed;

            await _clientRepository.UpdateAsync(client.Id!, client);
            await _reservationRepository.UpdateAsync(reservation.Id!, reservation);

            return ServiceResult<ReservationResponseDto>.Success(_mapper.Map<ReservationResponseDto>(reservation));
        }

        public async Task<ServiceResult<ReservationResponseDto>> CompleteReservationAsync(
            string reservationId,
            CompleteReservationRequestDto request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (string.IsNullOrWhiteSpace(reservationId) || !ObjectId.TryParse(reservationId, out _))
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Некоректний формат ідентифікатора бронювання.");

            if (request.DamageFine < 0)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "Сума штрафу за пошкодження не може бути від'ємною.");

            var reservation = await _reservationRepository.GetByIdAsync(reservationId);
            if (reservation == null)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.NotFound, $"Бронювання з ID '{reservationId}' не знайдено.");

            if (reservation.ReservationStatus != CourtReservationDocument.Status.Confirmed)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Conflict, $"Завершити можна лише підтверджене бронювання (поточний статус: {reservation.ReservationStatus}).");

            if (string.IsNullOrWhiteSpace(reservation.AthleteClientId))
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.Validation, "У бронюванні відсутній ідентифікатор клієнта.");

            var client = await _clientRepository.GetByIdAsync(reservation.AthleteClientId);
            if (client == null)
                return ServiceResult<ReservationResponseDto>.Failure(
                    ErrorType.NotFound, "Клієнта, пов'язаного з бронюванням, не знайдено.");

            decimal deposit = reservation.DepositCost ?? 0m;
            decimal appliedFine = Math.Min(request.DamageFine, deposit);
            decimal refundDeposit = deposit - appliedFine;

            reservation.DamageFine = appliedFine;
            reservation.ReservationStatus = CourtReservationDocument.Status.Completed;

            if (refundDeposit > 0)
            {
                client.AccountBalance = (client.AccountBalance ?? 0m) + refundDeposit;
                await _clientRepository.UpdateAsync(client.Id!, client);
            }

            await _reservationRepository.UpdateAsync(reservation.Id!, reservation);
            return ServiceResult<ReservationResponseDto>.Success(_mapper.Map<ReservationResponseDto>(reservation));
        }

        public async Task<decimal> CalculateTotalRevenueAsync(DateTime fromDate, DateTime toDate)
        {
            if (fromDate > toDate)
                throw new ArgumentException("Дата початку періоду не може бути пізнішою за дату завершення.", nameof(fromDate));

            var allReservations = await _reservationRepository.GetAllAsync();

            var revenue = allReservations
                .Where(r => r.ReservationStatus == CourtReservationDocument.Status.Completed
                         && r.StartTime.HasValue
                         && r.StartTime.Value >= fromDate
                         && r.StartTime.Value <= toDate)
                .Sum(r => (r.TotalCost ?? 0m) + (r.DamageFine ?? 0m));

            return Math.Round(revenue, 2);
        }

        public async Task<int> CountCompletedReservationsByClientAsync(string clientId)
        {
            if (string.IsNullOrWhiteSpace(clientId) || !ObjectId.TryParse(clientId, out _))
                throw new ArgumentException("Некоректний формат ідентифікатора клієнта.", nameof(clientId));

            var allReservations = await _reservationRepository.GetAllAsync();

            return allReservations.Count(r =>
                r.AthleteClientId == clientId &&
                r.ReservationStatus == CourtReservationDocument.Status.Completed);
        }

        public async Task<decimal> GetAverageReservationCostAsync()
        {
            var allReservations = await _reservationRepository.GetAllAsync();

            var paidReservations = allReservations
                .Where(r => r.ReservationStatus != CourtReservationDocument.Status.Reserved && r.TotalCost.HasValue)
                .Select(r => r.TotalCost!.Value)
                .ToList();

            if (paidReservations.Count == 0)
                return 0m;

            return Math.Round(paidReservations.Average(), 2);
        }
    }
}