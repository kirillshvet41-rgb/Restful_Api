using AutoMapper;
using MongoDB.Bson;
using Moq;
using Restful_API.Common;
using Restful_API.DTOs;
using Restful_API.Models;
using Restful_API.Repositories;
using Restful_API.Repository;
using Restful_API.Services;
using Xunit;

namespace Restful_API.Tests;

public class ReservationServiceTests
{
    private readonly Mock<IReservationRepository> _reservationRepoMock;
    private readonly Mock<ICourtRepository> _courtRepoMock;
    private readonly Mock<IClientRepository> _clientRepoMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly ReservationService _service;

    public ReservationServiceTests()
    {
        _reservationRepoMock = new Mock<IReservationRepository>();
        _courtRepoMock = new Mock<ICourtRepository>();
        _clientRepoMock = new Mock<IClientRepository>();
        _mapperMock = new Mock<IMapper>();

        _mapperMock
            .Setup(m => m.Map<CourtReservationDocument>(It.IsAny<ReserveSlotRequestDto>()))
            .Returns((ReserveSlotRequestDto req) => new CourtReservationDocument
            {
                SportCourtId = req.SportCourtId,
                AthleteClientId = req.AthleteClientId,
                StartTime = req.StartTime,
                DurationMinute = req.DurationMinute,
                NeedsLights = req.NeedsLights,
                RentedRockets = req.RentedRockets,
                RentedBalls = req.RentedBalls
            });

        _mapperMock
            .Setup(m => m.Map<ReservationResponseDto>(It.IsAny<CourtReservationDocument>()))
            .Returns((CourtReservationDocument doc) => new ReservationResponseDto
            {
                Id = doc.Id,
                SportCourtId = doc.SportCourtId,
                AthleteClientId = doc.AthleteClientId,
                CreatedAt = doc.CreatedAt,
                StartTime = doc.StartTime,
                DurationMinute = doc.DurationMinute,
                NeedsLights = doc.NeedsLights,
                RentedRockets = doc.RentedRockets,
                RentedBalls = doc.RentedBalls,
                TotalCost = doc.TotalCost,
                DepositCost = doc.DepositCost,
                DamageFine = doc.DamageFine,
                ReservationStatus = doc.ReservationStatus
            });

        _service = new ReservationService(
            _reservationRepoMock.Object,
            _courtRepoMock.Object,
            _clientRepoMock.Object,
            _mapperMock.Object);
    }

    private static string NewId() => ObjectId.GenerateNewId().ToString();

    [Fact]
    public async Task ReserveSlotAsync_ValidRequestWithEquipmentAndLights_CalculatesCostAndCreatesReservation()
    {
        var courtId = NewId();
        var clientId = NewId();
        var startTime = DateTime.UtcNow.AddHours(2);

        var court = new SportCourtDocument
        {
            Id = courtId,
            Name = "Центральний корт",
            Surface = SportCourtDocument.SurfaceType.Clay,
            Status = SportCourtDocument.CourtsStatus.Active,
            PriceForHour = 600m
        };

        var client = new AthleteClientDocument
        {
            Id = clientId,
            FullName = "Олександр Петренко",
            Email = "alex@example.com",
            PhoneNumber = "+380501234567",
            AccountBalance = 2000m
        };

        var request = new ReserveSlotRequestDto
        {
            SportCourtId = courtId,
            AthleteClientId = clientId,
            StartTime = startTime,
            DurationMinute = 90,
            NeedsLights = true,
            RentedRockets = 2,
            RentedBalls = 1
        };

        _courtRepoMock.Setup(r => r.GetByIdAsync(courtId)).ReturnsAsync(court);
        _clientRepoMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(client);
        _reservationRepoMock
            .Setup(r => r.GetByCourtAndPeriodAsync(courtId, startTime, startTime.AddMinutes(90)))
            .ReturnsAsync(new List<CourtReservationDocument>());
        _reservationRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<CourtReservationDocument>()))
            .Returns(Task.CompletedTask);

        var result = await _service.ReserveSlotAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(1260m, result.Data!.TotalCost);
        Assert.Equal(500m, result.Data.DepositCost);
        Assert.Equal(CourtReservationDocument.Status.Reserved, result.Data.ReservationStatus);

        _courtRepoMock.Verify(r => r.GetByIdAsync(courtId), Times.Once);
        _clientRepoMock.Verify(r => r.GetByIdAsync(clientId), Times.Once);
        _reservationRepoMock.Verify(r => r.CreateAsync(It.Is<CourtReservationDocument>(d =>
            d.TotalCost == 1260m &&
            d.DepositCost == 500m &&
            d.ReservationStatus == CourtReservationDocument.Status.Reserved)), Times.Once);
    }

    [Fact]
    public async Task ReserveSlotAsync_OverlappingExistingReservation_ReturnsConflictWithoutCreating()
    {
        var courtId = NewId();
        var clientId = NewId();
        var startTime = DateTime.UtcNow.AddHours(3);

        _courtRepoMock.Setup(r => r.GetByIdAsync(courtId)).ReturnsAsync(new SportCourtDocument
        {
            Id = courtId,
            Name = "Корт №2",
            Status = SportCourtDocument.CourtsStatus.Active,
            PriceForHour = 500m
        });

        _clientRepoMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(new AthleteClientDocument
        {
            Id = clientId,
            FullName = "Іван Коваль",
            AccountBalance = 1000m
        });

        _reservationRepoMock
            .Setup(r => r.GetByCourtAndPeriodAsync(courtId, startTime, startTime.AddMinutes(60)))
            .ReturnsAsync(new List<CourtReservationDocument>
            {
                new()
                {
                    Id = NewId(),
                    SportCourtId = courtId,
                    StartTime = startTime.AddMinutes(-30),
                    DurationMinute = 60
                }
            });

        var request = new ReserveSlotRequestDto
        {
            SportCourtId = courtId,
            AthleteClientId = clientId,
            StartTime = startTime,
            DurationMinute = 60
        };

        var result = await _service.ReserveSlotAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        _reservationRepoMock.Verify(r => r.CreateAsync(It.IsAny<CourtReservationDocument>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmReservationAsync_InsufficientBalance_ReturnsConflictAndDoesNotUpdateBalance()
    {
        var reservationId = NewId();
        var clientId = NewId();

        var reservation = new CourtReservationDocument
        {
            Id = reservationId,
            AthleteClientId = clientId,
            CreatedAt = DateTime.UtcNow,
            TotalCost = 800m,
            DepositCost = 500m,
            ReservationStatus = CourtReservationDocument.Status.Reserved
        };

        var client = new AthleteClientDocument
        {
            Id = clientId,
            FullName = "Марія Савченко",
            AccountBalance = 900m
        };

        _reservationRepoMock.Setup(r => r.GetByIdAsync(reservationId)).ReturnsAsync(reservation);
        _clientRepoMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(client);

        var result = await _service.ConfirmReservationAsync(reservationId);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal(900m, client.AccountBalance);
        _clientRepoMock.Verify(r => r.UpdateAsync(It.IsAny<string>(), It.IsAny<AthleteClientDocument>()), Times.Never);
        _reservationRepoMock.Verify(r => r.UpdateAsync(It.IsAny<string>(), It.IsAny<CourtReservationDocument>()), Times.Never);
    }

    [Fact]
    public async Task CompleteReservationAsync_FineExceedsDeposit_CapsFineAtDepositAndRefundsZero()
    {
        var reservationId = NewId();
        var clientId = NewId();

        var reservation = new CourtReservationDocument
        {
            Id = reservationId,
            AthleteClientId = clientId,
            DepositCost = 500m,
            ReservationStatus = CourtReservationDocument.Status.Confirmed
        };

        var client = new AthleteClientDocument
        {
            Id = clientId,
            FullName = "Денис Ткаченко",
            AccountBalance = 200m
        };

        _reservationRepoMock.Setup(r => r.GetByIdAsync(reservationId)).ReturnsAsync(reservation);
        _clientRepoMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(client);
        _reservationRepoMock.Setup(r => r.UpdateAsync(reservationId, reservation)).ReturnsAsync(true);

        var result = await _service.CompleteReservationAsync(
            reservationId,
            new CompleteReservationRequestDto { DamageFine = 900m });

        Assert.True(result.IsSuccess);
        Assert.Equal(500m, result.Data!.DamageFine);
        Assert.Equal(CourtReservationDocument.Status.Completed, result.Data.ReservationStatus);
        Assert.Equal(200m, client.AccountBalance);

        _clientRepoMock.Verify(r => r.UpdateAsync(It.IsAny<string>(), It.IsAny<AthleteClientDocument>()), Times.Never);
        _reservationRepoMock.Verify(r => r.UpdateAsync(reservationId, reservation), Times.Once);
    }

    [Fact]
    public async Task CalculateTotalRevenueAsync_EmptyRepository_ReturnsZero()
    {
        _reservationRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<CourtReservationDocument>());

        var revenue = await _service.CalculateTotalRevenueAsync(
            DateTime.UtcNow.AddDays(-7),
            DateTime.UtcNow);

        Assert.Equal(0m, revenue);
        _reservationRepoMock.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task CalculateTotalRevenueAsync_FromDateGreaterThanToDate_ThrowsArgumentException()
    {
        var fromDate = DateTime.UtcNow;
        var toDate = DateTime.UtcNow.AddDays(-1);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CalculateTotalRevenueAsync(fromDate, toDate));

        _reservationRepoMock.Verify(r => r.GetAllAsync(), Times.Never);
    }

    [Fact]
    public async Task CountCompletedReservationsByClientAsync_InvalidId_ThrowsArgumentException()
    {
        var invalidId = "not-a-valid-object-id";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CountCompletedReservationsByClientAsync(invalidId));
    }

    [Fact]
    public async Task GetAverageReservationCostAsync_MixOfStatuses_CalculatesAverageOnlyForPaidReservations()
    {
        var reservations = new List<CourtReservationDocument>
        {
            new() { Id = NewId(), ReservationStatus = CourtReservationDocument.Status.Completed, TotalCost = 600m },
            new() { Id = NewId(), ReservationStatus = CourtReservationDocument.Status.Confirmed, TotalCost = 900m },
            new() { Id = NewId(), ReservationStatus = CourtReservationDocument.Status.Reserved, TotalCost = 5000m }
        };

        _reservationRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(reservations);

        var average = await _service.GetAverageReservationCostAsync();

        Assert.Equal(750m, average);
        _reservationRepoMock.Verify(r => r.GetAllAsync(), Times.Once);
    }
}