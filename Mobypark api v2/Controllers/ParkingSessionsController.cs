using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services;
using Newtonsoft.Json.Linq;
using System;
using System.Security.Claims;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Route("parking-lots/{lotId}/sessions")]
    public class ParkingSessionsController : ControllerBase
    {
        private readonly ParkingSessionService _service;
        private readonly AppDbContext _context;
        private readonly ISessionStore _sessions;
        private readonly IUserStore _users;
        public ParkingSessionsController(ParkingSessionService service, AppDbContext context, ISessionStore sessions, IUserStore users)
        {
            _service = service;
            _context = context;
            _sessions = sessions;
            _users = users;
        }

        // Public endpoints (no auth) ---------------------------------
        // POST /parking-lots/{lotId}/sessions/start
        [HttpPost("start")]
        public async Task<IActionResult> StartSession([FromHeader(Name = "Session-Token")] string? token, int lotId, [FromBody] StartSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");
            if (request is null) return BadRequest("No update payload supplied");

            var session = await _sessions.GetByTokenAsync(token);
            if (session is null) return Unauthorized("Invalid or expired token");

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null) return Unauthorized("Invalid or expired token");


            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
                return BadRequest(new { error = "Missing required field: licensePlate" });

            try
            {
                // In real app: get user from JWT token. For public/test endpoint use testuser
                var username = "testuser";
                var parksession = await _service.StartSessionAsync(lotId, request.LicensePlate, username);
                return Ok(new { message = "Session started", parksession });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        // POST /parking-lots/{lotId}/sessions/stop
        [HttpPost("stop")]
        public async Task<IActionResult> StopSession([FromHeader(Name = "Session-Token")] string? token, int lotId, [FromBody] StopSessionDto request)
        {
            if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");
            if (request is null) return BadRequest("No update payload supplied");

            var session = await _sessions.GetByTokenAsync(token);
            if (session is null) return Unauthorized("Invalid or expired token");

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null) return Unauthorized("Invalid or expired token");

                try
                {
                    // Stop the session (sets Stopped)
                    var parksession = await _service.StopSessionAsync(lotId, request.LicensePlate);

                    // Load parking lot to read rates
                    var lot = await _context.ParkingLots.FindAsync(lotId);
                    if (lot == null)
                        return NotFound(new { error = "Parking lot not found" });

                    // Calculate amount due based on lot rates and session duration
                    var amount = CalculateAmount(lot, parksession);

                    return Ok(new
                    {
                        message = $"Session stopped for: {request.LicensePlate}",
                        amount = amount,
                        session
                    });
                }
                catch (InvalidOperationException ex)
                {
                    return Conflict(new { error = ex.Message });
                }
            
        }

        // GET /parking-lots/{lotId}/sessions
        [HttpGet]
        public async Task<IActionResult> GetSessions([FromHeader(Name = "Session-Token")] string? token, int lotId)
        {
            if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");


            var session = await _sessions.GetByTokenAsync(token);
            if (session is null) return Unauthorized("Invalid or expired token");

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null) return Unauthorized("Invalid or expired token");
            if (user.Role != Role.Admin) return Forbid("Insufficient permissions");
            // Load parking lot once
            var lot = await _context.ParkingLots.FindAsync(lotId);
            if (lot == null)
                return NotFound(new { error = "Parking lot not found" });

            var sessions = await _service.GetAllAsync(lotId);

            var result = new List<ParkingSessionResponseDto>();
            foreach (var parksession in sessions)
            {
                // Calculate amount due based on lot rates and session duration
                var amount = CalculateAmount(lot, parksession);

                result.Add(new ParkingSessionResponseDto
                {
                    Session = parksession,
                    Amount = amount
                });
            }

            return Ok(result);
        }

        // GET /parking-lots/{lotId}/sessions/{sessionId}
        [HttpGet("{sessionId}")]
        public async Task<IActionResult> GetSession([FromHeader(Name = "Session-Token")] string? token,  int lotId, int sessionId)
        {
            if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");


            var session = await _sessions.GetByTokenAsync(token);
            if (session is null) return Unauthorized("Invalid or expired token");

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null) return Unauthorized("Invalid or expired token");
            var parksession = await _service.GetByIdAsync(lotId, sessionId);
            if (parksession == null)
                return NotFound(new { error = "Session not found" });

            var lot = await _context.ParkingLots.FindAsync(lotId);
            if (lot == null)
                return NotFound(new { error = "Parking lot not found" });

            var amount = CalculateAmount(lot, parksession);

            var dto = new ParkingSessionResponseDto
            {
                Session = parksession,
                Amount = amount
            };

            return Ok(dto);
        }

        // DELETE /parking-lots/{lotId}/sessions/{sessionId}
        [HttpDelete("{sessionId}")]
        public async Task<IActionResult> DeleteSession([FromHeader(Name = "Session-Token")] string? token, int lotId, int sessionId)
        {
            if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
            if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");


            var session = await _sessions.GetByTokenAsync(token);
            if (session is null) return Unauthorized("Invalid or expired token");

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null) return Unauthorized("Invalid or expired token");
            if(user.Role != Role.Admin)
                return Forbid("Insufficient permissions");

            bool deleted = await _service.DeleteSessionAsync(lotId, sessionId);
            if (!deleted)
                return NotFound(new { error = "Session not found" });

            return Ok(new { status = "Deleted" });
        }

        /// <summary>
        /// Calculate amount to charge based on parking lot rates and session duration.
        /// Logic:
        /// - Round up to the nearest whole hour.
        /// - Full 24-hour blocks use DayTariff when DayTariff > 0.
        /// - Remaining hours charged at hourly Tariff.
        /// - Result rounded to 2 decimals.
        /// </summary>
        private decimal CalculateAmount(ParkingLot lot, ParkingSession session)
        {
            if (lot == null || session == null || !session.Stopped.HasValue)
                return 0m;

            var duration = session.Stopped.Value - session.Started;
            // Ensure at least 1 minute yields charge for 1 hour (business rule: minimum 1 hour)
            var totalHoursCeil = Math.Ceiling(Math.Max(duration.TotalMinutes, 1) / 60.0);
            if (totalHoursCeil <= 0) totalHoursCeil = 1;

            var totalHours = (int)totalHoursCeil;

            var days = totalHours / 24;
            var remainderHours = totalHours % 24;

            decimal amount = 0m;

            if (lot.DayTariff > 0 && days > 0)
            {
                amount += days * lot.DayTariff;
            }

            // Use hourly tariff for remainder hours (or for all hours if no DayTariff configured)
            if (remainderHours > 0)
            {
                amount += remainderHours * lot.Tariff;
            }
            else if (days == 0)
            {
                // If no full day and remainder 0 (shouldn't happen due to ceil) charge at least one hour
                amount += 1 * lot.Tariff;
            }

            return decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        }
    }

    public class StopSessionDto
    {
        public string LicensePlate { get; set; } = string.Empty;
    }

    public class CurrentUser
    {
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}
