using Microsoft.AspNetCore.Mvc;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using System.Security.Claims;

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

        // Public endpoints (no auth) ---------------------------------

        // POST /parking-lots/{lotId}/sessions/start
        [HttpPost("start")]
        public async Task<IActionResult> StartSession(int lotId, [FromBody] StartSessionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
                return BadRequest(new { error = "Missing required field: licensePlate" });

            try
            {
                // In real app: get user from JWT token. For public/test endpoint use testuser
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
        public async Task<IActionResult> StopSession(int lotId, [FromBody] StopSessionDto request)
        {
            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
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
            // In real app: check ADMIN role
            bool deleted = await _service.DeleteSessionAsync(lotId, sessionId);
            if (!deleted)
                return NotFound(new { error = "Session not found" });

            return Ok(new { status = "Deleted" });
        }

        // Internal endpoints (require auth / hidden from public API) --

        // POST /internal/parking-lots/{lotId}/sessions/start
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("~/internal/parking-lots/{lotId}/sessions/start")]
        public async Task<IActionResult> StartSessionInternal(int lotId, [FromBody] StartSessionRequest request)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
                return BadRequest(new { error = "Required field missing", field = "licenseplate" });

            try
            {
                var session = await _service.StartSessionAsync(lotId, request.LicensePlate, user.Username);
                return Ok(new { message = $"Session started for: {request.LicensePlate}", session });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        // POST /internal/parking-lots/{lotId}/sessions/stop
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("~/internal/parking-lots/{lotId}/sessions/stop")]
        public async Task<IActionResult> StopSessionInternal(int lotId, [FromBody] StopSessionDto request)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
                return BadRequest(new { error = "Required field missing", field = "licenseplate" });

            try
            {
                var session = await _service.StopSessionAsync(lotId, request.LicensePlate);
                return Ok(new { message = $"Session stopped for: {request.LicensePlate}", session });
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        // GET /internal/parking-lots/{lotId}/sessions
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("~/internal/parking-lots/{lotId}/sessions")]
        public async Task<IActionResult> GetSessionsInternal(int lotId)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            try
            {
                var sessions = await _service.GetAllAsync(lotId);

                // Filter sessions based on user role
                if (user.Role != "ADMIN")
                {
                    sessions = sessions.Where(s => s.User == user.Username).ToList();
                }

                return Ok(sessions);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        // GET /internal/parking-lots/{lotId}/sessions/{sessionId}
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("~/internal/parking-lots/{lotId}/sessions/{sessionId}")]
        public async Task<IActionResult> GetSessionInternal(int lotId, int sessionId)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            try
            {
                var session = await _service.GetByIdAsync(lotId, sessionId);
                if (session == null)
                    return NotFound(new { error = "Session not found" });

                if (user.Role != "ADMIN" && session.User != user.Username)
                    return Forbid();

                return Ok(session);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        // DELETE /internal/parking-lots/{lotId}/sessions/{sessionId}
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpDelete("~/internal/parking-lots/{lotId}/sessions/{sessionId}")]
        public async Task<IActionResult> DeleteSessionInternal(int lotId, int sessionId)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            if (user.Role != "ADMIN")
                return Forbid();

            try
            {
                var deleted = await _service.DeleteSessionAsync(lotId, sessionId);
                if (!deleted)
                    return NotFound(new { error = "Session not found" });

                return Ok(new { status = "Session deleted" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        private CurrentUser? GetCurrentUser()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            if (identity == null) return null;

            var usernameClaim = identity.FindFirst(ClaimTypes.Name);
            var roleClaim = identity.FindFirst(ClaimTypes.Role);

            if (usernameClaim == null || roleClaim == null) return null;

            return new CurrentUser
            {
                Username = usernameClaim.Value,
                Role = roleClaim.Value
            };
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