using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Models.Enums;
using Xunit;

// Minimal in-memory fake of a parking session service used by the controller.
// Implement the service interface so it can be passed into the controller without compile errors.
namespace Example
{
    public class ParkingsessionsTest : ParkingSessionService
    {
        private readonly Dictionary<int, List<ParkingSession>> _store = new();

        public ParkingsessionsTest(AppDbContext context) : base(context)
        {
        }

        public void Seed(int lotId, IEnumerable<ParkingSession> sessions)
        {
            _store[lotId] = new List<ParkingSession>(sessions);
        }

        // IParkingSessionService methods
        public Task<List<ParkingSession>> GetAllAsync(int lotId)
        {
            _store.TryGetValue(lotId, out var list);
            return Task.FromResult(list ?? new List<ParkingSession>());
        }

        public Task<ParkingSession?> GetByIdAsync(int lotId, int sessionId)
        {
            if (!_store.TryGetValue(lotId, out var list)) return Task.FromResult<ParkingSession?>(null);
            var s = list.Find(x => x.Id == sessionId);
            return Task.FromResult<ParkingSession?>(s);
        }

        // Not used in these tests but required by the interface.
        public Task<ParkingSession> StartSessionAsync(int lotId, string licensePlate, string user)
            => throw new NotImplementedException();
        public Task<ParkingSession> StopSessionAsync(int lotId, string licensePlate)
            => throw new NotImplementedException();
        public Task<bool> DeleteSessionAsync(int lotId, int sessionId)
            => Task.FromResult(false);
    }

    public class ParkingSessionsControllerTests
    {
        private sealed class NoopDiscountService : IDiscountService
        {
            public Task<DiscountValidationResult> ValidateAsync(string code, int userId, int parkingLotId, DateTimeOffset startUtc, DateTimeOffset endUtc, decimal originalAmount)
                => Task.FromResult(new DiscountValidationResult(true, null, 0m, originalAmount));

            public Task ApplyToReservationAsync(Reservation reservation, string code, int userId)
                => Task.CompletedTask;

            public Task ConfirmReservationDiscountAsync(int reservationId)
                => Task.CompletedTask;

            public Task ApplyToParkingSessionAsync(int parkingSessionId, string code, int userId, decimal originalAmount)
                => Task.CompletedTask;

            public Task ConfirmParkingSessionDiscountAsync(int parkingSessionId)
                => Task.CompletedTask;
        }

        private static AppDbContext CreateContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            var ctx = new AppDbContext(options);
            return ctx;
        }

        private static void AttachUser(ControllerBase controller, string username, Role role)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role.ToString())
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };
        }

        [Fact]
        public async Task GetSession_Returns_ParkingSessionResponseDto_With_CalculatedAmount()
        {
            // Arrange
            var ctx = CreateContext(nameof(GetSession_Returns_ParkingSessionResponseDto_With_CalculatedAmount));
            var lot = new ParkingLot { ID = 10, Name = "Test Lot", Location = "test", Tariff = 2.5m, DayTariff = 15m, Capacity = 10, Available = 5, Reserved = 0 };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var service = new ParkingsessionsTest(ctx);
            var baseTime = DateTime.UtcNow;
            var session = new ParkingSession
            {
                Id = 42,
                ParkingLotId = lot.ID,
                LicensePlate = "ABC123",
                User = "alice",
                Started = baseTime,
                Stopped = baseTime.AddHours(3) // exactly 3 hours session
            };
            ctx.ParkingSessions.Add(session);
            await ctx.SaveChangesAsync();

            // Seed the test service with the session  
            service.Seed(lot.ID, new[] { session });

            var controller = new ParkingSessionsController(service, ctx, new NoopDiscountService());
            AttachUser(controller, "alice", Role.Customer);

            // Act
            var actionResult = await controller.GetSession(lot.ID, session.Id);

            // Assert
            var ok = Assert.IsType<OkObjectResult>(actionResult);
            var dto = Assert.IsType<ParkingSessionResponseDto>(ok.Value);
            Assert.NotNull(dto.Session);
            // Recompute expected amount using controller logic (3 hours => ceil to 3 -> 3 * tariff)
            var expected = Math.Round(3 * lot.Tariff, 2, MidpointRounding.AwayFromZero);
            Assert.Equal(expected, dto.Amount);
            Assert.Equal(session.Id, dto.Session.Id);
        }

        [Fact]
        public async Task GetSessions_Returns_List_Of_ResponseDtos()
        {
            // Arrange
            var ctx = CreateContext(nameof(GetSessions_Returns_List_Of_ResponseDtos));
            var lot = new ParkingLot { ID = 20, Name = "Lot 20", Location = "test", Tariff = 5m, DayTariff = 0m, Capacity = 50, Available = 10, Reserved = 0 };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var service = new ParkingsessionsTest(ctx);
            var s1 = new ParkingSession { Id = 1, ParkingLotId = lot.ID, LicensePlate = "A", User = "u1", Started = DateTime.UtcNow.AddHours(-1), Stopped = DateTime.UtcNow };
            var s2 = new ParkingSession { Id = 2, ParkingLotId = lot.ID, LicensePlate = "B", User = "u2", Started = DateTime.UtcNow.AddHours(-26), Stopped = DateTime.UtcNow };
            ctx.ParkingSessions.Add(s1);
            ctx.ParkingSessions.Add(s2);
            await ctx.SaveChangesAsync();

            // Seed the test service with the sessions
            service.Seed(lot.ID, new[] { s1, s2 });
            var controller = new ParkingSessionsController(service, ctx, new NoopDiscountService());
            AttachUser(controller, "u1", Role.Admin);

            // Act
            var actionResult = await controller.GetSessions(lot.ID);

            // Assert
            var ok = Assert.IsType<OkObjectResult>(actionResult);
            var list = Assert.IsType<List<ParkingSessionResponseDto>>(ok.Value);
            Assert.Equal(2, list.Count);

            // Validate amounts are present and non-negative
            foreach (var item in list)
            {
                Assert.NotNull(item.Session);
                Assert.InRange(item.Amount, 0m, decimal.MaxValue);
            }
        }

        [Fact]
        public async Task GetAllFromUserSession_Returns_Unauthorized_When_No_User()
        {
            // Arrange
            var ctx = CreateContext(nameof(GetAllFromUserSession_Returns_Unauthorized_When_No_User));
            var service = new ParkingsessionsTest(ctx);
            var controller = new ParkingSessionsController(service, ctx, new NoopDiscountService());

            // Act
            var result = await controller.GetAllFromUserSession();

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task GetAllFromUserSession_Returns_Only_Current_User_Sessions()
        {
            // Arrange
            var ctx = CreateContext(nameof(GetAllFromUserSession_Returns_Only_Current_User_Sessions));
            var lot1 = new ParkingLot { ID = 1, Name = "L1", Location = "X", Tariff = 2m, DayTariff = 10m, Capacity = 10, Available = 10, Reserved = 0 };
            var lot2 = new ParkingLot { ID = 2, Name = "L2", Location = "Y", Tariff = 3m, DayTariff = 12m, Capacity = 10, Available = 10, Reserved = 0 };
            ctx.ParkingLots.Add(lot1);
            ctx.ParkingLots.Add(lot2);

            var now = DateTime.UtcNow;
            ctx.ParkingSessions.AddRange(
                new ParkingSession { Id = 1, ParkingLotId = lot1.ID, LicensePlate = "A", User = "bob", Started = now.AddHours(-2), Stopped = now.AddHours(-1) },
                new ParkingSession { Id = 2, ParkingLotId = lot2.ID, LicensePlate = "B", User = "bob", Started = now.AddHours(-5), Stopped = now },
                new ParkingSession { Id = 3, ParkingLotId = lot1.ID, LicensePlate = "C", User = "alice", Started = now.AddHours(-3), Stopped = now }
            );
            await ctx.SaveChangesAsync();

            var service = new ParkingsessionsTest(ctx);
            var controller = new ParkingSessionsController(service, ctx, new NoopDiscountService());
            AttachUser(controller, "bob", Role.Customer);

            // Act
            var actionResult = await controller.GetAllFromUserSession();

            // Assert
            var ok = Assert.IsType<OkObjectResult>(actionResult);
            var list = Assert.IsType<List<ParkingSession>>(ok.Value);
            Assert.Equal(2, list.Count);
            foreach (var s in list)
            {
                Assert.Equal("bob", s.User);
            }
        }

        [Fact]
        public async Task GetAllFromUserSession_Returns_Empty_List_When_No_Sessions()
        {
            // Arrange
            var ctx = CreateContext(nameof(GetAllFromUserSession_Returns_Empty_List_When_No_Sessions));
            ctx.ParkingLots.Add(new ParkingLot { ID = 5, Name = "Lot5", Location = "Z", Tariff = 1m, DayTariff = 0m, Capacity = 5, Available = 5, Reserved = 0 });
            ctx.ParkingSessions.Add(new ParkingSession
            {
                Id = 10,
                ParkingLotId = 5,
                LicensePlate = "XYZ",
                User = "someone",
                Started = DateTime.UtcNow.AddHours(-1),
                Stopped = DateTime.UtcNow
            });
            await ctx.SaveChangesAsync();

            var service = new ParkingsessionsTest(ctx);
            var controller = new ParkingSessionsController(service, ctx, new NoopDiscountService());
            AttachUser(controller, "nobody", Role.Customer);

            // Act
            var result = await controller.GetAllFromUserSession();

            // Assert
            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsType<List<ParkingSession>>(ok.Value);
            Assert.Empty(list);
        }
    }
}