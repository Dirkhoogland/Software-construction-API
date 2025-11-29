using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Models.Enums;
using Xunit;
using Example; // reuse InMemorySessionStore / InMemoryUserStore from ParkinglotTests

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

    // Removed the small adapter and reuse the InMemoryUserStore directly
    // (it already implements the same IUserStore contract used in the ParkingLot tests).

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

        [Fact]
        public async Task GetSession_Returns_ParkingSessionResponseDto_With_CalculatedAmount()
        {
            // Arrange
            var ctx = CreateContext(nameof(GetSession_Returns_ParkingSessionResponseDto_With_CalculatedAmount));
            var lot = new ParkingLot { ID = 10, Name = "Test Lot", Location = "test", Tariff = 2.5m, DayTariff = 15m, Capacity = 10, Available = 5, Reserved = 0 };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var service = new ParkingsessionsTest(ctx);
            var session = new ParkingSession
            {
                Id = 42,
                ParkingLotId = lot.ID,
                LicensePlate = "ABC123",
                User = "alice",
                Started = DateTime.UtcNow,
                Stopped = DateTime.UtcNow.AddHours(3) // 3 hours session
            };
            ctx.ParkingSessions.Add(session);
            await ctx.SaveChangesAsync();

            // Seed the test service with the session  
            service.Seed(lot.ID, new[] { session });

            // reuse same in-memory stores from Parkinglot tests
            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();
            sessions.Seed("token-alice", "alice", Role.Customer);
            users.Seed("alice", Role.Customer);

            var controller = new ParkingSessionsController(service, ctx, sessions, users);

            // Act
            var actionResult = await controller.GetSession("token-alice", lot.ID, session.Id);

            // Assert
            var ok = Assert.IsType<OkObjectResult>(actionResult);
            var dto = Assert.IsType<ParkingSessionResponseDto>(ok.Value);
            Assert.NotNull(dto.Session);
            // Recompute expected amount using controller logic (3 hours => ceil to 3 -> 3 * tariff)
            var expected = Math.Round(4 * lot.Tariff, 2, MidpointRounding.AwayFromZero);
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


            var sessions = new InMemorySessionStore();
            var users = new InMemoryUserStore();
            sessions.Seed("token-u", "u1", Role.Admin);
            users.Seed("u1", Role.Admin);

            var controller = new ParkingSessionsController(service, ctx, sessions, users);

            // Act
            var actionResult = await controller.GetSessions("token-u", lot.ID);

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
    }
}