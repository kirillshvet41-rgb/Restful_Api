using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using Restful_API.DTOs;
using Restful_API.Models;
using Restful_API.Repositories;
using Restful_API.Repository;

namespace Restful_API.Controllers
{
    [ApiController]
    [Route("api/courts")]
    public class CourtsController : ControllerBase
    {
        private readonly ICourtRepository _courtRepository;
        private readonly IMapper _mapper;

        public CourtsController(ICourtRepository courtRepository, IMapper mapper)
        {
            _courtRepository = courtRepository;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var courts = await _courtRepository.GetAllAsync();
            return Ok(_mapper.Map<List<CourtResponseDto>>(courts));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID.");

            var court = await _courtRepository.GetByIdAsync(id);
            if (court == null)
                return NotFound($"Корт з ID = {id} не знайдено.");

            return Ok(_mapper.Map<CourtResponseDto>(court));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCourtDto dto)
        {
            var entity = _mapper.Map<SportCourtDocument>(dto);
            entity.Id = null;

            await _courtRepository.CreateAsync(entity);
            var response = _mapper.Map<CourtResponseDto>(entity);
            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateCourtDto dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID.");

            var existing = await _courtRepository.GetByIdAsync(id);
            if (existing == null)
                return NotFound($"Корт з ID = {id} не знайдено.");

            _mapper.Map(dto, existing);
            await _courtRepository.UpdateAsync(id, existing);
            return NoContent();
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Patch(string id, [FromBody] UpdateCourtDto dto) =>
            await Update(id, dto);

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID.");

            var deleted = await _courtRepository.DeleteAsync(id);
            if (!deleted)
                return NotFound($"Корт з ID = {id} не знайдено.");

            return NoContent();
        }
    }
}