using Microsoft.AspNetCore.Mvc;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services.Security;
using Mobypark_api_v2.Services.Stores;

namespace Mobypark_api_v2.Controllers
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
		public async Task<IActionResult> Register([FromBody] RegisterRequest? request)
		{
			if (request is null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.Name))
			{
				return BadRequest("Invalid input");
			}

			var username = request.Username.Trim();
			if (await _users.UsernameExistsAsync(username))
			{
				return Conflict("Username already taken");
			}

			var user = new User
			{
				Username = username,
				Email = username.Contains('@') ? username : $"{username}@example.local",
				Password = _hasher.Hash(request.Password),
				Role = "USER"
			};

			await _users.AddAsync(user);
			return StatusCode(201, "User created");
		}

		[HttpPost("login")]
		public async Task<IActionResult> Login([FromBody] LoginRequest? request)
		{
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
				Role = user.Role,
				Name = user.Username,
				DateTimeExp = DateTime.UtcNow.Add(SessionLifetime)
			};
			await _sessions.AddAsync(session);
			return Ok(new { message = "User logged in", session_token = token });
		}

		[HttpGet("logout")]
		public async Task<IActionResult> Logout()
		{
			var token = GetBearerTokenFromHeader(Request.Headers["Authorization"].ToString());
			if (string.IsNullOrEmpty(token))
			{
				return BadRequest("Invalid session token");
			}
			await _sessions.RemoveAsync(token);
			// Even if it didn't exist, consider it logged out for idempotency
			{
				return Ok("User logged out");
			}
		}

		[HttpGet("profile")]
		public async Task<IActionResult> GetProfile()
		{
			var token = GetBearerTokenFromHeader(Request.Headers["Authorization"].ToString());
			if (string.IsNullOrEmpty(token)) return Unauthorized("Invalid or expired token");

			if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");
			var session = await _sessions.GetByTokenAsync(token);
			if (session is null) return Unauthorized("Invalid or expired token");

			var user = await _users.GetByUsernameAsync(session.Username);
			if (user is null) return Unauthorized("Invalid or expired token");

			return Ok(new { username = user.Username, email = user.Email, role = user.Role });
		}

		public class ProfileUpdateRequest
		{
			public string? Name { get; set; }
			public string? Password { get; set; }
		}

		[HttpPut("profile")]
		public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateRequest? request)
		{
			var token = GetBearerTokenFromHeader(Request.Headers["Authorization"].ToString());
			if (string.IsNullOrEmpty(token)) return Unauthorized("Invalid or expired token");

			if (!await _sessions.IsValidAsync(token)) return Unauthorized("Invalid or expired token");
			var session = await _sessions.GetByTokenAsync(token);
			if (session is null) return Unauthorized("Invalid or expired token");

			var user = await _users.GetByUsernameAsync(session.Username);
			if (user is null) return Unauthorized("Invalid or expired token");

			if (!string.IsNullOrWhiteSpace(request?.Password))
			{
				user.Password = _hasher.Hash(request!.Password!);
			}

			// Name is not stored on User model; keep for future DB extension.
			await _users.UpdateAsync(user);
			return Ok("User updated successfully");
		}

		private static string? GetBearerTokenFromHeader(string? authorizationHeader)
		{
			if (string.IsNullOrWhiteSpace(authorizationHeader)) return null;
			const string prefix = "Bearer ";
			if (authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				return authorizationHeader.Substring(prefix.Length).Trim();
			}
			// Also accept raw token for flexibility
			return authorizationHeader.Trim();
		}
	}
}
