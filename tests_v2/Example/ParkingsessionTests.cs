using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using Xunit;
namespace Example
{
    // Minimal in-file fakes for stores used by the controller.
    // Renamed to avoid collisions with other test files.
    internal class TestSessionStore : ISessionStore
    {
        private readonly Dictionary<string, Session> _map = new();

        public Task AddAsync(Session session)
        {
            _map[session.Token] = session;
            return Task.CompletedTask;
        }

        public Task<Session?> GetByTokenAsync(string token)
        {
            _map.TryGetValue(token, out var s);
            return Task.FromResult<Session?>(s);
        }

        public Task RemoveAsync(string token)
        {
            _map.Remove(token);
            return Task.CompletedTask;
        }

        public Task<bool> IsValidAsync(string token) =>
            Task.FromResult(!string.IsNullOrWhiteSpace(token) && _map.ContainsKey(token));

        public Task UpdateUsernameAsync(string token, string newUsername)
        {
            if (_map.TryGetValue(token, out var s))
                s.Username = newUsername;
            return Task.CompletedTask;
        }

        // Helper for tests
        public void Seed(string token, string username, string role = "Customer")
        {
            _map[token] = new Session
            {
                Token = token,
                Username = username,
                Role = role,
                Name = username,
                DateTimeExp = DateTime.UtcNow.AddHours(1)
            };
        }
    }

    internal class TestUserStore : IUserStore
    {
        private readonly Dictionary<string, User> _map = new();

        public Task AddAsync(User user)
        {
            _map[user.Username] = user;
            return Task.CompletedTask;
        }

        public Task<User?> GetByIdAsync(int id) =>
            Task.FromResult(_map.Values.FirstOrDefault(u => u.ID == id));

        public Task<User?> GetByUsernameAsync(string username)
        {
            _map.TryGetValue(username, out var u);
            return Task.FromResult<User?>(u);
        }

        public Task<bool> UsernameExistsAsync(string username) =>
            Task.FromResult(_map.ContainsKey(username));

        public Task UpdateAsync(User user)
        {
            _map[user.Username] = user;
            return Task.CompletedTask;
        }

        // Helper for tests
        public void Seed(string username, string role = "Customer")
        {
            _map[username] = new User
            {
                ID = _map.Count + 1,
                Username = username,
                Email = $"{username}@example.test",
                Password = "x",
                Role = role
            };
        }
    }

    public class ParkingSessionsControllerTests
    {
        private static AppDbContext CreateContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            var ctx = new AppDbContext(options);
            return ctx;
        }

        private ParkingSessionsController CreateController(AppDbContext ctx, TestSessionStore sessions, TestUserStore users)
        {
            var service = new ParkingSessionService(ctx);
            return new ParkingSessionsController(service, ctx, sessions, users);
        }

        [Fact]
        public async Task GetSessions_ReturnsNotFound_WhenParkingLotMissing()
        {
            var ctx = CreateContext(nameof(GetSessions_ReturnsNotFound_WhenParkingLotMissing));
            var sessions = new TestSessionStore();
            var users = new TestUserStore();
            var controller = CreateController(ctx, sessions, users);

            var result = await controller.GetSessions(null, 999);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetSessions_ReturnsOk_WithCalculatedAmounts()
        {
            var ctx = CreateContext(nameof(GetSessions_ReturnsOk_WithCalculatedAmounts));

            // Create parking lot with tariff 2.5 per hour
            var lot = new ParkingLot
            {
                ID = 1,
                Name = "TestLot",
                Location = "Here",
                Capacity = 10,
                Available = 10,
                Tariff = 2.5m,
                DayTariff = 0m
            };
            ctx.ParkingLots.Add(lot);

            // Add a session started 3 hours ago, stopped 1 hour ago (duration 2 hours)
            var session = new ParkingSession
            {
                ParkingLotId = lot.ID,
                LicensePlate = "ABC-123",
                User = "u1",
                Started = DateTime.UtcNow.AddHours(-3),
                Stopped = DateTime.UtcNow.AddHours(-1)
            };
            ctx.ParkingSessions.Add(session);
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx, new TestSessionStore(), new TestUserStore());

            var result = await controller.GetSessions(null, lot.ID);
            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsAssignableFrom<IEnumerable<ParkingSessionResponseDto>>(ok.Value);
            var dto = list.FirstOrDefault();
            Assert.NotNull(dto);


            Assert.Equal(7.50m, dto!.Amount);
            Assert.Equal("ABC-123", dto.Session.LicensePlate);
        }

        [Fact]
        public async Task GetSession_ReturnsNotFound_WhenSessionMissing()
        {
            var ctx = CreateContext(nameof(GetSession_ReturnsNotFound_WhenSessionMissing));
            var controller = CreateController(ctx, new TestSessionStore(), new TestUserStore());

            var result = await controller.GetSession(null, 1, 999);
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetSession_ReturnsOk_WithAmount()
        {
            var ctx = CreateContext(nameof(GetSession_ReturnsOk_WithAmount));

            var lot = new ParkingLot
            {
                ID = 1,
                Name = "Lot1",
                Location = "L",
                Capacity = 10,
                Available = 10,
                Tariff = 3.0m,
                DayTariff = 0m
            };
            ctx.ParkingLots.Add(lot);

            var ps = new ParkingSession
            {
                ParkingLotId = lot.ID,
                LicensePlate = "XYZ-9",
                User = "u2",
                Started = DateTime.UtcNow.AddHours(-2),
                Stopped = DateTime.UtcNow
            };
            ctx.ParkingSessions.Add(ps);
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx, new TestSessionStore(), new TestUserStore());

            var result = await controller.GetSession(null, lot.ID, ps.Id);
            var ok = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<ParkingSessionResponseDto>(ok.Value);

            Assert.Equal(9.00m, dto.Amount);
            Assert.Equal("XYZ-9", dto.Session.LicensePlate);
        }

        [Fact]
        public async Task DeleteSession_Forbid_WhenUserNotAdmin()
        {
            var ctx = CreateContext(nameof(DeleteSession_Forbid_WhenUserNotAdmin));
            // seed a session to attempt to delete
            var ps = new ParkingSession
            {
                ParkingLotId = 1,
                LicensePlate = "DEL-1",
                User = "alice",
                Started = DateTime.UtcNow.AddHours(-1)
            };
            ctx.ParkingSessions.Add(ps);
            await ctx.SaveChangesAsync();

            var sessions = new TestSessionStore();
            var users = new TestUserStore();

            // seed session token as non-admin
            sessions.Seed("user-token", "alice", role: "Customer");
            users.Seed("alice", role: "Customer");

            var controller = CreateController(ctx, sessions, users);

            var result = await controller.DeleteSession("user-token", ps.ParkingLotId, ps.Id);
            // controller returns Forbid when user.Role != "ADMIN"
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task DeleteSession_Ok_WhenAdminAndSessionExists()
        {
            var ctx = CreateContext(nameof(DeleteSession_Ok_WhenAdminAndSessionExists));

            var ps = new ParkingSession
            {
                ParkingLotId = 7,
                LicensePlate = "DEL-2",
                User = "bob",
                Started = DateTime.UtcNow.AddHours(-2)
            };
            ctx.ParkingSessions.Add(ps);
            await ctx.SaveChangesAsync();

            var sessions = new TestSessionStore();
            var users = new TestUserStore();

            // seed admin token and user
            sessions.Seed("admin-token", "bob", role: "ADMIN");
            users.Seed("bob", role: "ADMIN");

            var controller = CreateController(ctx, sessions, users);

            var result = await controller.DeleteSession("admin-token", ps.ParkingLotId, ps.Id);
            var ok = Assert.IsType<OkObjectResult>(result);
            var value = ok.Value;
            // ensure the service removed the session from DB
            var exists = await ctx.ParkingSessions.FindAsync(ps.Id);
            Assert.Null(exists);
        }

        [Fact]
        public async Task StartSession_BadRequest_WhenRequestNull()
        {
            var ctx = CreateContext(nameof(StartSession_BadRequest_WhenRequestNull));
            var sessions = new TestSessionStore();
            var users = new TestUserStore();
            sessions.Seed("t1", "u1");
            users.Seed("u1");

            var controller = CreateController(ctx, sessions, users);

            var result = await controller.StartSession("t1", 1, null);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task StartSession_Conflict_WhenAlreadyActive()
        {
            var ctx = CreateContext(nameof(StartSession_Conflict_WhenAlreadyActive));

            // create an active session in DB
            var existing = new ParkingSession
            {
                ParkingLotId = 42,
                LicensePlate = "ACT-1",
                User = "sam",
                Started = DateTime.UtcNow.AddHours(-1),
                Stopped = null
            };
            ctx.ParkingSessions.Add(existing);
            await ctx.SaveChangesAsync();

            var sessions = new TestSessionStore();
            var users = new TestUserStore();
            sessions.Seed("token-s", "sam");
            users.Seed("sam");

            var controller = CreateController(ctx, sessions, users);

            var req = new StartSessionRequest { LicensePlate = "ACT-1" };

            var result = await controller.StartSession("token-s", existing.ParkingLotId, req);
            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task StartSession_Ok_WhenNewSession()
        {
            var ctx = CreateContext(nameof(StartSession_Ok_WhenNewSession));

            var sessions = new TestSessionStore();
            var users = new TestUserStore();
            sessions.Seed("tnew", "eve");
            users.Seed("eve");

            var controller = CreateController(ctx, sessions, users);

            var req = new StartSessionRequest { LicensePlate = "NEW-77" };

            var result = await controller.StartSession("tnew", 100, req);
            var ok = Assert.IsType<OkObjectResult>(result);

            // anonymous object: { message = "Session started", parksession }
            var value = ok.Value!;
            var parksessionProp = value.GetType().GetProperty("parksession", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            Assert.NotNull(parksessionProp);
            var parksession = parksessionProp!.GetValue(value) as ParkingSession;
            Assert.NotNull(parksession);
            Assert.Equal("NEW-77", parksession!.LicensePlate);
            Assert.Equal(100, parksession.ParkingLotId);
        }

        [Fact]
        public async Task StopSession_Ok_ReturnsAmountAndSession()
        {
            var ctx = CreateContext(nameof(StopSession_Ok_ReturnsAmountAndSession));

            var lot = new ParkingLot
            {
                ID = 55,
                Name = "StopLot",
                Location = "L",
                Capacity = 5,
                Available = 5,
                Tariff = 4.0m,
                DayTariff = 0m
            };
            ctx.ParkingLots.Add(lot);

            var ps = new ParkingSession
            {
                ParkingLotId = lot.ID,
                LicensePlate = "STOP-1",
                User = "tom",
                Started = DateTime.UtcNow.AddHours(-3),
                Stopped = null
            };
            ctx.ParkingSessions.Add(ps);
            await ctx.SaveChangesAsync();

            var sessions = new TestSessionStore();
            var users = new TestUserStore();
            sessions.Seed("st-token", "tom");
            users.Seed("tom");

            var controller = CreateController(ctx, sessions, users);

            var dto = new StopSessionDto { LicensePlate = "STOP-1" };
            var result = await controller.StopSession("st-token", lot.ID, dto);

            var ok = Assert.IsType<OkObjectResult>(result);
            var value = ok.Value!;
            // anonymous object contains 'amount' property
            var amountProp = value.GetType().GetProperty("amount", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            Assert.NotNull(amountProp);
            var amount = (decimal)Convert.ChangeType(amountProp!.GetValue(value)!, typeof(decimal));

            Assert.Equal(16.00m, amount);
        }
    }
}