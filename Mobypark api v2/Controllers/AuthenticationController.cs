using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
namespace Mobypark_api_v2
{
	[ApiController]
	[Route("")]
	public class AuthController : ControllerBase
	{
		private readonly IPasswordHasher _hasher;
		private readonly IUserStore _users;
		private readonly ISessionStore _sessions;
		private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(1);

		public AuthController(IPasswordHasher hasher, IUserStore users, ISessionStore sessions)
		{
			_hasher = hasher;
			_users = users;
			_sessions = sessions;
		}

		[HttpPost("register")]
		[AllowAnonymous]
		public async Task<IActionResult> Register([FromBody] RegisterRequest? request)
		{
			if (!ModelState.IsValid) return BadRequest(ModelState);
			if (request is null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.Name))
			{
				return BadRequest("Invalid input");
			}

			var username = request.Username.Trim();
			var email = request.Email.Trim();
			if (await _users.UsernameExistsAsync(username))
			{
				return Conflict("Username already taken");
			}

			if (await _users.EmailExistsAsync(email))
			{
				return Conflict("Email already taken");
			}

			// Determine target role: default to Customer if none supplied.
			var targetRole = request.Role.GetValueOrDefault(Role.Customer);

			if (targetRole == Role.SuperAdmin)
			{
				// Never allow creating SuperAdmin via public register endpoint.
				return StatusCode(403, "SuperAdmin accounts cannot be created via this endpoint");
			}

			if (targetRole == Role.Admin)
			{
				// Creating an Admin requires the caller to be authenticated AND have Admin or SuperAdmin role.
				if (!(User?.Identity?.IsAuthenticated ?? false))
				{
					return Unauthorized("Admin creation requires authentication");
				}
				var callerRoleClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
				if (string.IsNullOrWhiteSpace(callerRoleClaim) || (callerRoleClaim != Role.Admin.ToString() && callerRoleClaim != Role.SuperAdmin.ToString()))
				{
					return Forbid();
				}
			}

			// Public users can only create Customer accounts; we enforced Admin path above.
			if (targetRole != Role.Customer && targetRole != Role.Admin)
			{
				return StatusCode(403, "Unsupported role for registration");
			}

			var user = new User
			{
				Username = username,
				Email = email,
				Password = _hasher.Hash(request.Password),
				Role = targetRole
			};

			await _users.AddAsync(user);
			return StatusCode(201, "User created");
		}

		[HttpPost("login")]
		[AllowAnonymous]
		public async Task<IActionResult> Login([FromBody] LoginRequest? request)
		{
			if (!ModelState.IsValid) return BadRequest(ModelState);
			if (request is null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
			{
				return BadRequest("Missing credentials");
			}

			var user = await _users.GetByUsernameAsync(request.Username.Trim());
			if (user is null || !_hasher.Verify(request.Password, user.Password))
			{
				return Unauthorized("Invalid credentials");
			}

			var token = Guid.NewGuid().ToString();
			var session = new Session
			{
				Token = token,
				Username = user.Username,
				Role = user.Role.ToString(),
				Name = user.Username,
				DateTimeExp = DateTime.UtcNow.Add(SessionLifetime)
			};
			await _sessions.AddAsync(session);
			return Ok(new { message = "User logged in", session_token = token, role = user.Role.ToString() });
		}

		[HttpGet("logout")]
		public async Task<IActionResult> Logout([FromHeader(Name = "Session-Token")] string? token)
		{
			// Read the session token directly from the custom header
			if (string.IsNullOrWhiteSpace(token))
			{
				return BadRequest("Invalid session token");
			}

			if (!await _sessions.IsValidAsync(token))
			{
				return BadRequest("Invalid session token");
			}

			await _sessions.RemoveAsync(token);
			return Ok("User logged out");
		}

		[HttpGet("profile")]
		public async Task<IActionResult> GetProfile()
		{
			if (!Request.Headers.TryGetValue("Session-Token", out var tokenValues)) return Unauthorized("Missing session token");
			var token = tokenValues.FirstOrDefault();

			if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
			if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");

			var session = await _sessions.GetByTokenAsync(token);
			if (session is null) return Unauthorized("Invalid or expired token");

			var user = await _users.GetByUsernameAsync(session.Username);
			if (user is null) return Unauthorized("Invalid or expired token");

			return Ok(new { username = user.Username, email = user.Email, role = user.Role.ToString() });
		}

		public class ProfileUpdateRequest
		{
			public string? Name { get; set; }
			// Optional new username
			public string? Username { get; set; }
			public string? Password { get; set; }
		}

		[HttpPut("profile")]
		public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateRequest? request)
		{
			if (!Request.Headers.TryGetValue("Session-Token", out var tokenValues)) return Unauthorized("Missing session token");
			var token = tokenValues.FirstOrDefault();

			if (string.IsNullOrWhiteSpace(token)) return Unauthorized("Invalid or expired token");
			if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");
			if (request is null) return BadRequest("No update payload supplied");

			var session = await _sessions.GetByTokenAsync(token);
			if (session is null) return Unauthorized("Invalid or expired token");

			var user = await _users.GetByUsernameAsync(session.Username);
			if (user is null) return Unauthorized("Invalid or expired token");

			bool changed = false;

			// Handle username change
			if (!string.IsNullOrWhiteSpace(request.Username) && request.Username != user.Username)
			{
				var newUsername = request.Username.Trim();
				if (newUsername.Length < 3) return BadRequest("Username too short");
				if (await _users.UsernameExistsAsync(newUsername)) return Conflict("Username already taken");
				var oldUsername = user.Username;
				user.Username = newUsername;
				// If email followed the pattern username@example.local, update it too
				if (user.Email.Equals(oldUsername + "@example.local", StringComparison.OrdinalIgnoreCase))
				{
					user.Email = newUsername + "@example.local";
				}
				await _sessions.UpdateUsernameAsync(token, newUsername); // keep current session aligned
				changed = true;
			}

			// Handle password change
			if (!string.IsNullOrWhiteSpace(request.Password))
			{
				if (request.Password.Length < 6) return BadRequest("Password too short");
				user.Password = _hasher.Hash(request.Password);
				changed = true;
			}

			if (!changed)
			{
				return BadRequest("No valid changes supplied");
			}

			await _users.UpdateAsync(user);
			return Ok(new { message = "User updated successfully", username = user.Username, email = user.Email });
		}

		// Removed Bearer header parsing helper; we now rely on a dedicated Session-Token header via [FromHeader]
	}
}
