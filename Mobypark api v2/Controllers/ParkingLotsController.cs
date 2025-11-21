using Microsoft.AspNetCore.Mvc;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Models.Enums;


namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Route("parking-lots")]
    public class ParkingLotsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ISessionStore _sessions;
        private readonly IUserStore _users;

        public ParkingLotsController(AppDbContext context, ISessionStore sessions, IUserStore users)
        {
            _context = context;
            _sessions = sessions;
            _users = users;
        }

        // POST /parking-lots
        [HttpPost]
        public async Task<IActionResult> CreateParkingLot([FromHeader(Name = "Session-Token")] string? token, [FromBody] CreateParkingLotDto dto)
        {
            if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");

            var session = await _sessions.GetByTokenAsync(token);
            if (session is null) return Unauthorized("Invalid or expired token");

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null) return Unauthorized("Invalid or expired token");
            if (user.Role != Role.Admin) return Forbid("Insufficient permissions");

            if (dto is null) return BadRequest("No payload supplied");
            if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest(new { error = "Missing required field: name" });
            if (string.IsNullOrWhiteSpace(dto.Location)) return BadRequest(new { error = "Missing required field: location" });
            if (dto.Capacity <= 0) return BadRequest(new { error = "Capacity must be greater than zero" });
            if (dto.Available < 0 || dto.Reserved < 0) return BadRequest(new { error = "Available and Reserved cannot be negative" });
            if (dto.Available > dto.Capacity || dto.Reserved > dto.Capacity) return BadRequest(new { error = "Available/Reserved cannot exceed Capacity" });
            if (dto.Tariff < 0 || dto.DayTariff < 0) return BadRequest(new { error = "Tariff values cannot be negative" });

            var lot = new ParkingLot
            {
                Name = dto.Name,
                Location = dto.Location,
                Capacity = dto.Capacity,
                Available = dto.Available,
                Reserved = dto.Reserved,
                Tariff = dto.Tariff,
                DayTariff = dto.DayTariff
            };

            _context.ParkingLots.Add(lot);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetParkingLot), new { id = lot.ID }, lot);
        }

        // GET /parking-lots/{id} - helper used by CreatedAtAction
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetParkingLot(int id)
        {
            var lot = await _context.ParkingLots.FindAsync(id);
            if (lot == null) return NotFound(new { error = "Parking lot not found" });
            return Ok(lot);
        }
    }

    public class CreateParkingLotDto
    {
        public string Name { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; } = 0;
        public int Available { get; set; } = 0;
        public int Reserved { get; set; } = 0;
        public decimal Tariff { get; set; } = 0m;
        public decimal DayTariff { get; set; } = 0m;
    }
}