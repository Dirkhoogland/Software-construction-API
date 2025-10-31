using Microsoft.AspNetCore.Mvc;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [Route("parking-lots/{lotId}/sessions")]
    public class ParkingSessionsController : ControllerBase
    {
        private readonly ParkingSessionService _service;

        public ParkingSessionsController(ParkingSessionService service)
        {
            _service = service;
        }

        // POST /parking-lots/{lotId}/sessions/start
        [HttpPost("start")]
        public async Task<IActionResult> StartSession(int lotId, [FromBody] StartSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.LicensePlate))
                return BadRequest(new { error = "Missing required field: licensePlate" });

            try
            {
                // In echte versie: haal user uit JWT-token
                var username = "testuser";
                var session = await _service.StartSessionAsync(lotId, request.LicensePlate, username);
                return Ok(new { message = "Session started", session });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        // POST /parking-lots/{lotId}/sessions/stop
        [HttpPost("stop")]
        public async Task<IActionResult> StopSession(int lotId, [FromBody] StartSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.LicensePlate))
                return BadRequest(new { error = "Missing required field: licensePlate" });

            try
            {
                var session = await _service.StopSessionAsync(lotId, request.LicensePlate);
                return Ok(new { message = "Session stopped", session });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        // GET /parking-lots/{lotId}/sessions
        [HttpGet]
        public async Task<IActionResult> GetSessions(int lotId)
        {
            var sessions = await _service.GetAllAsync(lotId);
            return Ok(sessions);
        }

        // GET /parking-lots/{lotId}/sessions/{sessionId}
        [HttpGet("{sessionId}")]
        public async Task<IActionResult> GetSession(int lotId, int sessionId)
        {
            var session = await _service.GetByIdAsync(lotId, sessionId);
            if (session == null)
                return NotFound(new { error = "Session not found" });

            return Ok(session);
        }

        // DELETE /parking-lots/{lotId}/sessions/{sessionId}
        [HttpDelete("{sessionId}")]
        public async Task<IActionResult> DeleteSession(int lotId, int sessionId)
        {
            // In echte versie: controleer of user ADMIN is
            bool deleted = await _service.DeleteSessionAsync(lotId, sessionId);
            if (!deleted)
                return NotFound(new { error = "Session not found" });

            return Ok(new { status = "Deleted" });
        }
    }

    // DTO voor start/stop requests
    public class StartSessionRequest
    {
        public string LicensePlate { get; set; } = null!;
    }
}