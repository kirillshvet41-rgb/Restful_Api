using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using Restful_API.Common;
using Restful_API.DTOs;
using Restful_API.Repositories;
using Restful_API.Repository;
using Restful_API.Services;

namespace Restful_API.Controllers
{
    [ApiController]
    [Route("api/reservations")]
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservationService;
        private readonly IReservationRepository _reservationRepository;
        private readonly IMapper _mapper;

        public ReservationsController(
            IReservationService reservationService,
            IReservationRepository reservationRepository,
            IMapper mapper)
        {
            _reservationService = reservationService;
            _reservationRepository = reservationRepository;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var reservations = await _reservationRepository.GetAllAsync();
            return Ok(_mapper.Map<List<ReservationResponseDto>>(reservations));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID бронювання.");

            var reservation = await _reservationRepository.GetByIdAsync(id);
            if (reservation == null)
                return NotFound($"Бронювання з ID '{id}' не знайдено.");

            return Ok(_mapper.Map<ReservationResponseDto>(reservation));
        }

        [HttpPost("reserve")]
        public async Task<IActionResult> ReserveSlot([FromBody] ReserveSlotRequestDto request)
        {
            var result = await _reservationService.ReserveSlotAsync(request);
            if (!result.IsSuccess)
                return MapError(result.ErrorType, result.ErrorMessage);

            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        [HttpPost("{id}/confirm")]
        public async Task<IActionResult> Confirm(string id)
        {
            var result = await _reservationService.ConfirmReservationAsync(id);
            if (!result.IsSuccess)
                return MapError(result.ErrorType, result.ErrorMessage);

            return Ok(result.Data);
        }

        [HttpPost("{id}/complete")]
        public async Task<IActionResult> Complete(string id, [FromBody] CompleteReservationRequestDto request)
        {
            var result = await _reservationService.CompleteReservationAsync(id, request);
            if (!result.IsSuccess)
                return MapError(result.ErrorType, result.ErrorMessage);

            return Ok(result.Data);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID бронювання.");

            var deleted = await _reservationRepository.DeleteAsync(id);
            if (!deleted)
                return NotFound($"Бронювання з ID '{id}' не знайдено.");

            return NoContent();
        }

        private IActionResult MapError(ErrorType errorType, string? message) => errorType switch
        {
            ErrorType.Validation => BadRequest(message),
            ErrorType.NotFound => NotFound(message),
            ErrorType.Conflict => Conflict(message),
            _ => BadRequest(message)
        };
    }
}