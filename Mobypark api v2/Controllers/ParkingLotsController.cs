using System;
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

        // PUT /parking-lots/{id}
        // This update will SKIP any field that is null/empty/default in the payload.
        // Use nullable DTO so omitted fields are null; certain textual defaults (e.g. "default", "n/a", "unknown") are treated as skip.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateParkingLot([FromHeader(Name = "Session-Token")] string? token, int id, [FromBody] UpdateParkingLotDto dto)
        {
            //if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            //if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");

            //var session = await _sessions.GetByTokenAsync(token);
            //if (session is null) return Unauthorized("Invalid or expired token");

            //var user = await _users.GetByUsernameAsync(session.Username);
            //if (user is null) return Unauthorized("Invalid or expired token");
            //if (user.Role != "ADMIN") return Forbid("Insufficient permissions");

            if (dto is null) return BadRequest("No payload supplied");

            var lot = await _context.ParkingLots.FindAsync(id);
            if (lot == null) return NotFound(new { error = "Parking lot not found" });

            // Helper to detect textual "default" placeholders
            static bool IsDefaultString(string? s)
                => string.IsNullOrWhiteSpace(s)
                    || s.Trim().Equals("string", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("n/a", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("na", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase);

            // Effective values: if a field is not provided (null) or considered "default" -> keep existing
            var newName = IsDefaultString(dto.Name) ? lot.Name : dto.Name!;
            var newLocation = IsDefaultString(dto.Location) ? lot.Location : dto.Location!;
            var newCapacity = (dto.Capacity.HasValue && dto.Capacity.Value != 0) ? dto.Capacity.Value : lot.Capacity;
            var newAvailable = (dto.Available.HasValue && dto.Available.Value != 0) ? dto.Available.Value : lot.Available;
            var newReserved = (dto.Reserved.HasValue && dto.Reserved.Value != 0) ? dto.Reserved.Value : lot.Reserved;
            var newTariff = (dto.Tariff.HasValue && dto.Tariff.Value != 0m) ? dto.Tariff.Value : lot.Tariff;
            var newDayTariff = (dto.DayTariff.HasValue && dto.DayTariff.Value != 0m) ? dto.DayTariff.Value : lot.DayTariff;

            // Validate invariants on effective values
            if (newCapacity <= 0) return BadRequest(new { error = "Capacity must be greater than zero" });
            if (newAvailable < 0 || newReserved < 0) return BadRequest(new { error = "Available and Reserved cannot be negative" });
            if (newAvailable > newCapacity || newReserved > newCapacity) return BadRequest(new { error = "Available/Reserved cannot exceed Capacity" });
            if (newTariff < 0 || newDayTariff < 0) return BadRequest(new { error = "Tariff values cannot be negative" });

            // Apply only provided (non-default) values
            if (!IsDefaultString(dto.Name)) lot.Name = dto.Name!;
            if (!IsDefaultString(dto.Location)) lot.Location = dto.Location!;
            if (dto.Capacity.HasValue && dto.Capacity.Value != 0) lot.Capacity = dto.Capacity.Value;
            if (dto.Available.HasValue && dto.Available.Value != 0) lot.Available = dto.Available.Value;
            if (dto.Reserved.HasValue && dto.Reserved.Value != 0) lot.Reserved = dto.Reserved.Value;
            if (dto.Tariff.HasValue && dto.Tariff.Value != 0m) lot.Tariff = dto.Tariff.Value;
            if (dto.DayTariff.HasValue && dto.DayTariff.Value != 0m) lot.DayTariff = dto.DayTariff.Value;

            _context.ParkingLots.Update(lot);
            await _context.SaveChangesAsync();

            return Ok(lot);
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

    // Nullable DTO for updates — fields that are null or detected as "default" will be skipped during update
    public class UpdateParkingLotDto
    {
        public string? Name { get; set; }
        public string? Location { get; set; }
        public int? Capacity { get; set; }
        public int? Available { get; set; }
        public int? Reserved { get; set; }
        public decimal? Tariff { get; set; }
        public decimal? DayTariff { get; set; }
    }
}