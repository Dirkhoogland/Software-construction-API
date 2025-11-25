using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Xunit;


namespace Example
{
    // In-memory fakes for stores used by the controller
    internal class InMemorySessionStore : ISessionStore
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

        // Use the enum type for role
        public void Seed(string token, string username, Role role = Role.Customer)
        {
            _map[token] = new Session
            {
                Token = token,
                Username = username,
                Role = "USER",
                Name = username,
                DateTimeExp = System.DateTime.UtcNow.AddHours(1)
            };
        }
    }

    internal class InMemoryUserStore : IUserStore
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

        // Use the enum type for role
        public void Seed(string username, Role role = Role.Customer)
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

    public class ParkingLotsControllerTests
    {
        private static AppDbContext CreateContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            return new AppDbContext(options);
        }

        private ParkingLotsController CreateController(AppDbContext ctx, InMemorySessionStore sessions, InMemoryUserStore users)
            => new ParkingLotsController(ctx, sessions, users);

        [Fact]
        public async Task CreateParkingLot_ReturnsUnauthorized_WhenTokenMissing()
        {
            var ctx = CreateContext(nameof(CreateParkingLot_ReturnsUnauthorized_WhenTokenMissing));
            var controller = CreateController(ctx, new InMemorySessionStore(), new InMemoryUserStore());

            var dto = new CreateParkingLotDto
            {
                Name = "L",
                Location = "Here",
                Capacity = 1,
                Available = 1,
                Reserved = 0,
                Tariff = 1m,
                DayTariff = 0m
            };

            var result = await controller.CreateParkingLot(null, dto);
            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task CreateParkingLot_ReturnsForbid_WhenUserNotAdmin()
        {
            var ctx = CreateContext(nameof(CreateParkingLot_ReturnsForbid_WhenUserNotAdmin));
            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();
            sessions.Seed("token-user", "alice", role: Role.Customer);
            users.Seed("alice", role: Role.Customer);

            var controller = CreateController(ctx, sessions, users);

            var dto = new CreateParkingLotDto
            {
                Name = "L",
                Location = "Here",
                Capacity = 5,
                Available = 5,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 10m
            };

            var result = await controller.CreateParkingLot("token-user", dto);
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task CreateParkingLot_Creates_WhenAdmin()
        {
            var ctx = CreateContext(nameof(CreateParkingLot_Creates_WhenAdmin));
            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();

            sessions.Seed("admin-token", "admin", role: Role.Admin);
            users.Seed("admin", role: Role.Admin);

            var controller = CreateController(ctx, sessions, users);

            var dto = new CreateParkingLotDto
            {
                Name = "NewLot",
                Location = "There",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 3.5m,
                DayTariff = 20m
            };

            var actionResult = await controller.CreateParkingLot("admin-token", dto);
            var created = Assert.IsType<CreatedAtActionResult>(actionResult);
            var createdLot = Assert.IsType<ParkingLot>(created.Value);
            Assert.Equal("NewLot", createdLot.Name);

            var persisted = await ctx.ParkingLots.FindAsync(createdLot.ID);
            Assert.NotNull(persisted);
            Assert.Equal("There", persisted!.Location);
        }

        [Fact]
        public async Task UpdateParkingLot_Skips_Default_Or_Zero_Fields()
        {
            var ctx = CreateContext(nameof(UpdateParkingLot_Skips_Default_Or_Zero_Fields));

            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();

            sessions.Seed("admin-token", "admin", role: Role.Admin);
            users.Seed("admin", role: Role.Admin);
            var lot = new ParkingLot
            {
                ID = 7,
                Name = "Original",
                Location = "OrigLoc",
                Capacity = 100,
                Available = 80,
                Reserved = 5,
                Tariff = 2.5m,
                DayTariff = 20m
            };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            // Use the seeded stores (was creating fresh ones by mistake)
            var controller = CreateController(ctx, sessions, users);

            var dto = new UpdateParkingLotDto
            {
                Name = "default",   // treated as skip by controller's helper
                Location = null,    // skip
                Capacity = 0,       // skip (zero treated as omitted)
                Available = 0,      // skip
                Reserved = 0,       // skip
                Tariff = 0m,        // skip
                DayTariff = 0m      // skip
            };

            var result = await controller.UpdateParkingLot("admin-token", lot.ID, dto);
            var ok = Assert.IsType<OkObjectResult>(result);
            var updated = Assert.IsType<ParkingLot>(ok.Value);

            Assert.Equal("Original", updated.Name);
            Assert.Equal("OrigLoc", updated.Location);
            Assert.Equal(100, updated.Capacity);
            Assert.Equal(80, updated.Available);
            Assert.Equal(5, updated.Reserved);
            Assert.Equal(2.5m, updated.Tariff);
            Assert.Equal(20m, updated.DayTariff);
        }

        [Fact]
        public async Task UpdateParkingLot_ReturnsNotFound_WhenMissing()
        {

            var ctx = CreateContext(nameof(UpdateParkingLot_ReturnsNotFound_WhenMissing));

            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();

            sessions.Seed("admin-token", "admin", role: Role.Admin);
            users.Seed("admin", role: Role.Admin);

            var controller = CreateController(ctx, sessions, users);

            var dto = new UpdateParkingLotDto { Name = "X" };
            var result = await controller.UpdateParkingLot("admin-token", 9999, dto);
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task UpdateParkingLot_BadRequest_WhenEffectiveCapacityInvalid()
        {
            var ctx = CreateContext(nameof(UpdateParkingLot_BadRequest_WhenEffectiveCapacityInvalid));

            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();

            sessions.Seed("admin-token", "admin", role: Role.Admin);
            users.Seed("admin", role: Role.Admin);
            var lot = new ParkingLot
            {
                ID = 10,
                Name = "L",
                Location = "L",
                Capacity = 5,
                Available = 3,
                Reserved = 0,
                Tariff = 1m,
                DayTariff = 0m
            };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx, sessions, users);

            // Provide a negative capacity (applied because it's non-zero) -> effective capacity <= 0 -> BadRequest
            var dto = new UpdateParkingLotDto { Capacity = -1 };
            var result = await controller.UpdateParkingLot("admin-token", lot.ID, dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}