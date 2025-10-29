using Microsoft.AspNetCore.Mvc;
using ParkingAPI.Models;
using ParkingAPI.Services;

namespace ParkingAPI.Controllers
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

        // POST /parking-lots/{id}/sessions/start
        [HttpPost("start")]
        public IActionResult StartSession(int lotId, [FromBody] StartSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.LicensePlate))
                return BadRequest(new { error = "Missing required field: licensePlate" });

            try
            {
                // In echte versie: haal user uit JWT-token
                var username = "testuser";
                var session = _service.StartSession(lotId, request.LicensePlate, username);
                return Ok(new { message = "Session started", session });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        // POST /parking-lots/{id}/sessions/stop
        [HttpPost("stop")]
        public IActionResult StopSession(int lotId, [FromBody] StartSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.LicensePlate))
                return BadRequest(new { error = "Missing required field: licensePlate" });

            try
            {
                var session = _service.StopSession(lotId, request.LicensePlate);
                return Ok(new { message = "Session stopped", session });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
        }

        // GET /parking-lots/{id}/sessions
        [HttpGet]
        public IActionResult GetSessions(int lotId)
        {
            var sessions = _service.GetAll(lotId);
            return Ok(sessions);
        }

        // GET /parking-lots/{id}/sessions/{sessionId}
        [HttpGet("{sessionId}")]
        public IActionResult GetSession(int lotId, int sessionId)
        {
            var session = _service.GetById(lotId, sessionId);
            if (session == null)
                return NotFound(new { error = "Session not found" });
            return Ok(session);
        }

        // DELETE /parking-lots/{id}/sessions/{sessionId}
        [HttpDelete("{sessionId}")]
        public IActionResult DeleteSession(int lotId, int sessionId)
        {
            // In echte versie: controleer of user ADMIN is
            bool deleted = _service.DeleteSession(lotId, sessionId);
            if (!deleted)
                return NotFound(new { error = "Session not found" });

            return Ok(new { status = "Deleted" });
        }
    }
}
