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
    [Route("api/clients")]
    public class ClientsController : ControllerBase
    {
        private readonly IClientRepository _clientRepository;
        private readonly IMapper _mapper;

        public ClientsController(IClientRepository clientRepository, IMapper mapper)
        {
            _clientRepository = clientRepository;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var clients = await _clientRepository.GetAllAsync();
            return Ok(_mapper.Map<List<ClientResponseDto>>(clients));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID.");

            var client = await _clientRepository.GetByIdAsync(id);
            if (client == null)
                return NotFound($"Клієнта з ID = {id} не знайдено.");

            return Ok(_mapper.Map<ClientResponseDto>(client));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateClientDto dto)
        {
            var entity = _mapper.Map<AthleteClientDocument>(dto);
            entity.Id = null;
            entity.RegistrationDate = DateTime.UtcNow;

            await _clientRepository.CreateAsync(entity);
            var response = _mapper.Map<ClientResponseDto>(entity);
            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateClientDto dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID.");

            var existing = await _clientRepository.GetByIdAsync(id);
            if (existing == null)
                return NotFound($"Клієнта з ID = {id} не знайдено.");

            _mapper.Map(dto, existing);
            await _clientRepository.UpdateAsync(id, existing);
            return NoContent();
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Patch(string id, [FromBody] UpdateClientDto dto) =>
            await Update(id, dto);

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return BadRequest("Некоректний формат ID.");

            var deleted = await _clientRepository.DeleteAsync(id);
            if (!deleted)
                return NotFound($"Клієнта з ID = {id} не знайдено.");

            return NoContent();
        }
    }
}