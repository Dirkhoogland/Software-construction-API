using System;
using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using System.Diagnostics.CodeAnalysis;

namespace Mobypark_api_v2.Services
{
    [ExcludeFromCodeCoverage]
    public class AuthService
    {
        private readonly AppDbContext _context;

        // In-memory session storage (use distinct name to avoid collision with Models.Session)
        private static readonly ConcurrentDictionary<string, InMemorySession> Sessions = new();
        private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(2);

        public AuthService(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
                return (false, "Request payload is required.");

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return (false, "Username, email and password are required.");

            var username = request.Username.Trim();

            bool exists = await _context.Users
                .AsNoTracking()
                .AnyAsync(u => u.Username == username, cancellationToken)
                .ConfigureAwait(false);

            if (exists)
                return (false, "Username is already in use.");

            var user = new User
            {
                Username = username,
                Email = string.IsNullOrWhiteSpace(request.Email) ? EnsureEmail(username) : request.Email.Trim(),
                Password = HashPassword(request.Password),
                Role = Role.Customer
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            return (true, "User registered successfully.");
        }

        public async Task<(bool Success, string Message, string? Token)> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
                return (false, "Request payload is required.", null);

            var username = request.Username?.Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
                return (false, "Username and password are required.", null);

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == username, cancellationToken)
                .ConfigureAwait(false);

            if (user == null || !VerifyPassword(request.Password, user.Password))
                return (false, "Invalid credentials.", null);

            var token = Guid.NewGuid().ToString("N");
            var session = new InMemorySession
            {
                Token = token,
                Username = user.Username,
                Role = user.Role.ToString(),
                Name = user.Username,
                DateTimeExp = DateTime.UtcNow.Add(SessionLifetime)
            };

            Sessions[token] = session;

            return (true, "Login successful.", token);
        }

        public bool Logout(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return false;

            return Sessions.TryRemove(token, out _);
        }

        public InMemorySession? ValidateSession(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;

            if (!Sessions.TryGetValue(token, out var session))
                return null;

            if (session.DateTimeExp <= DateTime.UtcNow)
            {
                Sessions.TryRemove(token, out _);
                return null;
            }

            return session;
        }

        public async Task<User?> GetUserFromTokenAsync(string token, CancellationToken cancellationToken = default)
        {
            var session = ValidateSession(token);
            if (session == null) return null;

            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == session.Username, cancellationToken)
                .ConfigureAwait(false);
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }

        private static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(storedHash)) return false;

            var hashedPassword = HashPassword(password);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(hashedPassword),
                Encoding.UTF8.GetBytes(storedHash)
            );
        }

        private static string EnsureEmail(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return "unknown@example.local";
            return username.Contains('@') ? username : $"{username}@example.local";
        }
    }

    // Internal in-memory session representation used by AuthService
    public class InMemorySession
    {
        public string Token { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string Role { get; set; } = null!;
        public string Name { get; set; } = null!;
        public DateTime DateTimeExp { get; set; }
    }
}


namespace Mobypark_api_v2.Services.Security
{
    [ExcludeFromCodeCoverage]
    public class SessionTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly ISessionStore _sessions;
        private readonly IUserStore _users;

        public SessionTokenAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock,
            ISessionStore sessions,
            IUserStore users) : base(options, logger, encoder, clock)
        {
            _sessions = sessions;
            _users = users;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var token = Request.Headers["Session-Token"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(token))
            {
                return AuthenticateResult.NoResult();
            }

            var isValid = await _sessions.IsValidAsync(token);
            if (!isValid)
            {
                return AuthenticateResult.Fail("Invalid session token");
            }

            var session = await _sessions.GetByTokenAsync(token);
            if (session is null)
            {
                return AuthenticateResult.Fail("Session not found");
            }

            var user = await _users.GetByUsernameAsync(session.Username);
            if (user is null)
            {
                return AuthenticateResult.Fail("User not found");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email ?? user.Username + "@example.local"),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
            };

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return AuthenticateResult.Success(ticket);
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = 401;
            return Task.CompletedTask;
        }

        protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = 403;
            return Task.CompletedTask;
        }
    }
}

