using Microsoft.AspNetCore.Mvc;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using System.Security.Claims;

namespace Mobypark_api_v2.Controllers
{
    [ApiController]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("internal/parking-lots/{lotId}/sessions")]
    public class ParkingLotSessionsController : ControllerBase
    {
        private readonly ParkingSessionService _parkingSessionService;

        public ParkingLotSessionsController(ParkingSessionService parkingSessionService)
        {
            _parkingSessionService = parkingSessionService;
        }

        // POST /parking-lots/{lotId}/sessions/start
        [HttpPost("start")]
        public async Task<IActionResult> StartSession(int lotId, [FromBody] StartSessionRequest request)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
                return BadRequest(new { error = "Required field missing", field = "licenseplate" });

            try
            {
                var session = await _parkingSessionService.StartSessionAsync(lotId, request.LicensePlate, user.Username);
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

        // POST /parking-lots/{lotId}/sessions/stop
        [HttpPost("stop")]
        public async Task<IActionResult> StopSession(int lotId, [FromBody] StopSessionRequest request)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            if (string.IsNullOrWhiteSpace(request?.LicensePlate))
                return BadRequest(new { error = "Required field missing", field = "licenseplate" });

            try
            {
                var session = await _parkingSessionService.StopSessionAsync(lotId, request.LicensePlate);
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

        // GET /parking-lots/{lotId}/sessions
        [HttpGet]
        public async Task<IActionResult> GetSessions(int lotId)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            try
            {
                var sessions = await _parkingSessionService.GetAllAsync(lotId);
                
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

        // GET /parking-lots/{lotId}/sessions/{sessionId}
        [HttpGet("{sessionId}")]
        public async Task<IActionResult> GetSession(int lotId, int sessionId)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            try
            {
                var session = await _parkingSessionService.GetByIdAsync(lotId, sessionId);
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

        // DELETE /parking-lots/{lotId}/sessions/{sessionId}
        [HttpDelete("{sessionId}")]
        public async Task<IActionResult> DeleteSession(int lotId, int sessionId)
        {
            var user = GetCurrentUser();
            if (user == null)
                return Unauthorized(new { error = "Unauthorized: Invalid or missing session token" });

            if (user.Role != "ADMIN")
                return Forbid();

            try
            {
                var deleted = await _parkingSessionService.DeleteSessionAsync(lotId, sessionId);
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


   

    public class StopSessionRequest
    {
        public string LicensePlate { get; set; } = string.Empty;
    }

    public class CurrentUser
    {
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}