using System;
using Microsoft.AspNetCore.Mvc;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Models.Enums;
using Microsoft.AspNetCore.Authorization;


namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Authorize]
    [Route("parking-lots")]
    public class ParkingLotsController : ControllerBase
    {
        private readonly AppDbContext _context;
        public ParkingLotsController(AppDbContext context)
        {
            _context = context;
        }

        private IActionResult BadRequestError(string message)
            => BadRequest(new Dictionary<string, object> { ["error"] = message });

        // POST /parking-lots
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateParkingLot([FromBody] CreateParkingLotDto dto)
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Unauthorized();

            if (dto is null) return BadRequestError("No payload supplied");
            if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequestError("Missing required field: name");
            if (string.IsNullOrWhiteSpace(dto.Location)) return BadRequestError("Missing required field: location");
            if (dto.Capacity <= 0) return BadRequestError("Capacity must be greater than zero");
            if (dto.Available < 0 || dto.Reserved < 0) return BadRequestError("Available and Reserved cannot be negative");
            if (dto.Available > dto.Capacity || dto.Reserved > dto.Capacity) return BadRequestError("Available/Reserved cannot exceed Capacity");
            if (dto.Tariff < 0 || dto.DayTariff < 0) return BadRequestError("Tariff values cannot be negative");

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
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateParkingLot(int id, [FromBody] UpdateParkingLotDto dto)
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Unauthorized();

            if (dto is null) return BadRequest("No payload supplied");

            var lot = await _context.ParkingLots.FindAsync(id);
            if (lot == null) return NotFound(new { error = "Parking lot not found" });

            // Helper to detect textual "default" placeholders
            static bool IsDefaultString(string? s)
                => string.IsNullOrWhiteSpace(s)
                    || s.Trim().Equals("string", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("default", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("na", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("n/a", StringComparison.OrdinalIgnoreCase)
                    || s.Trim().Equals("n.a.", StringComparison.OrdinalIgnoreCase)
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

        // GET /parking-lots/{id}/vehicles
        // Admin-only overview of all vehicles associated with a parking lot (via sessions history)
        [HttpGet("{id:int}/vehicles")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetVehiclesForParkingLot(int id)
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Unauthorized();

            var lot = _context.ParkingLots.FirstOrDefault(pl => pl.ID == id);
            if (lot == null) return NotFound(new { error = "Parking lot not found" });

            // find license plates that have sessions in this lot
            var plates = _context.ParkingSessions
                .Where(s => s.ParkingLotId == id)
                .Select(s => s.LicensePlate)
                .Distinct()
                .ToList();

            // Vehicles that match those plates
            var vehicles = _context.Vehicles
                .Where(v => plates.Contains(v.LicensePlate))
                .Select(v => new VehicleOverviewDto
                {
                    LicensePlate = v.LicensePlate,
                    Make = v.Make,
                    Model = v.Model,
                    Color = v.Color,
                    Year = v.Year,
                    RegisteredAt = v.CreatedAt
                })
                .ToList();

            return Ok(new { parkingLotId = id, count = vehicles.Count, vehicles });
        }

        // GET /parking-lots/{id}/checkins?page={page}&pageSize={pageSize}
        // Admin-only overview of check-in activities (ParkingSessions) with pagination
        [HttpGet("{id:int}/checkins")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetCheckInsForParkingLot(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Unauthorized();

            var lot = _context.ParkingLots.FirstOrDefault(pl => pl.ID == id);
            if (lot == null) return NotFound(new { error = "Parking lot not found" });

            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;
            const int maxPageSize = 100;
            pageSize = Math.Min(pageSize, maxPageSize);

            var query = _context.ParkingSessions
                .Where(s => s.ParkingLotId == id)
                .OrderByDescending(s => s.Started);

            var total = query.Count();
            var items = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new CheckInOverviewDto
                {
                    LicensePlate = s.LicensePlate,
                    Started = s.Started,
                    Stopped = s.Stopped
                })
                .ToList();

            var result = new
            {
                parkingLotId = id,
                page,
                pageSize,
                total,
                totalPages = (int)Math.Ceiling(total / (double)pageSize),
                items
            };

            return Ok(result);
        }

        // DELETE /parking-lots/{id}
        // Soft delete: only ADMIN allowed; enforce integrity checks
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SoftDeleteParkingLot(int id)
        {
            var username = User?.Identity?.Name;
            if (string.IsNullOrWhiteSpace(username)) return Unauthorized();

            var lot = await _context.ParkingLots.FindAsync(id);
            if (lot == null) return NotFound(new { error = "Parking lot not found" });

            if (lot.IsDeleted)
            {
                // Already deleted; idempotent OK
                return Ok(new { message = $"Parkeerplaats {id} is al gedeactiveerd." });
            }

            // Controle 1: Actieve of toekomstige reserveringen gekoppeld aan deze parkeerplaats
            var now = DateTimeOffset.UtcNow;
            var activeStatuses = new[] { Status.Pending, Status.Confirmed };
            // SQLite provider has limited translation for DateTimeOffset comparisons.
            // Filter status and lot in DB, then apply EndTime comparison in memory.
            var hasBlockingReservations = _context.Reservations
                .Where(r => r.ParkingLotId == id)
                .Where(r => activeStatuses.Contains(r.Status))
                .AsEnumerable()
                .Any(r => r.EndTime >= now);

            if (hasBlockingReservations)
            {
                return Conflict(new
                {
                    code = "RESERVATIONS_ACTIVE",
                    message = "Soft delete geweigerd: er zijn actieve of toekomstige reserveringen voor deze parkeerplaats."
                });
            }

            // Controle 2: Onvoltooide/openstaande sessies als proxy voor betalingen (geen directe koppeling naar Payment)
            var hasOpenSessions = _context.ParkingSessions.Any(s => s.ParkingLotId == id && s.Stopped == null);
            if (hasOpenSessions)
            {
                return Conflict(new
                {
                    code = "PAYMENTS_OPEN",
                    message = "Soft delete geweigerd: er zijn openstaande parkeer sessies die mogelijk betalingen vereisen."
                });
            }

            // Voer soft delete uit
            lot.IsDeleted = true;
            _context.ParkingLots.Update(lot);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Parkeerplaats {id} succesvol gedeactiveerd." });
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

    // Nullable DTO for updates � fields that are null or detected as "default" will be skipped during update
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

    public class VehicleOverviewDto
    {
        public string LicensePlate { get; set; } = string.Empty;
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Color { get; set; }
        public int? Year { get; set; }
        public DateTime RegisteredAt { get; set; }
    }

    public class CheckInOverviewDto
    {
        public string LicensePlate { get; set; } = string.Empty;
        public DateTime Started { get; set; }
        public DateTime? Stopped { get; set; }
    }
}