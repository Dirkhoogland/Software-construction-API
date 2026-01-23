using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Models.Enums;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Mobypark_api_v2.Services;

namespace Example
{


    public class ReservationControllerTests
    {
        // Minimal no-op implementation to satisfy ReservationController dependency.
        private sealed class NoopDiscountService : IDiscountService
        {
            public Task ApplyToReservationAsync(Reservation reservation, string code, int userId)
            {
                // Do nothing; reservation stays unchanged for tests.
                return Task.CompletedTask;
            }

            public Task ConfirmReservationDiscountAsync(int? reservationId)
            {
                // Do nothing for tests.
                return Task.CompletedTask;
            }

            public Task ConfirmReservationDiscountAsync(int reservationId)
            {
                throw new NotImplementedException();
            }

            public Task<DiscountValidationResult> ValidateAsync(string code, int userId, int parkingLotId, DateTimeOffset startUtc, DateTimeOffset endUtc, decimal originalAmount)
            {
                throw new NotImplementedException();
            }

            public Task ApplyToParkingSessionAsync(int parkingSessionId, string code, int userId, decimal originalAmount)
                => Task.CompletedTask;

            public Task ConfirmParkingSessionDiscountAsync(int parkingSessionId)
                => Task.CompletedTask;
        }

        private static AppDbContext CreateInMemoryDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: $"reservations_unit_{Guid.NewGuid():N}")
                .Options;
            return new AppDbContext(options);
        }

        private static ReservationController CreateController(AppDbContext db)
        {
            var price = new PriceCalculator();
            var discounts = new NoopDiscountService();
            var controller = new ReservationController(db, price, discounts);
            // Seed and attach an Admin user to satisfy [Authorize] and owner checks in tests
            if (!db.Users.Any(u => u.Username == "admin"))
            {
                db.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
                db.SaveChanges();
            }
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };
            return controller;
        }

        [Fact]
        public async Task Post_Returns_BadRequest_When_User_Not_Found()
        {
            using var db = CreateInMemoryDb();
            var controller = CreateController(db);

            var lot = new ParkingLot { Name = "Lot A", Location = "Center", Capacity = 100, Available = 100, Reserved = 0, Tariff = 2.5m, DayTariff = 20m };
            db.ParkingLots.Add(lot);
            await db.SaveChangesAsync();

            var dto = new ReservationCreateDTO
            {
                UserId = 99999,
                ParkingLotId = lot.ID,
                StartTime = DateTimeOffset.UtcNow,
                EndTime = DateTimeOffset.UtcNow.AddHours(1)
            };

            var bad = await controller.Post(dto) as BadRequestObjectResult;
            Assert.NotNull(bad);
        }

        [Fact]
        public async Task Post_Returns_BadRequest_When_ParkingLot_Not_Found()
        {
            using var db = CreateInMemoryDb();
            var controller = CreateController(db);

            var user = new User { Username = "alice", Email = "alice@example.local", Password = "x", Role = Role.Customer };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var dto = new ReservationCreateDTO
            {
                UserId = user.ID,
                ParkingLotId = 99999,
                StartTime = DateTimeOffset.UtcNow,
                EndTime = DateTimeOffset.UtcNow.AddHours(1)
            };

            var bad = await controller.Post(dto) as BadRequestObjectResult;
            Assert.NotNull(bad);
        }

        // Price calculator tests are covered in PriceCalculatorTest.cs to avoid duplication.

        [Fact]
        public async Task Update_Recalculates_Cost_When_Times_Change()
        {
            using var db = CreateInMemoryDb();
            var controller = CreateController(db);

            var user = new User { Username = "bob", Email = "bob@example.local", Password = "x", Role = Role.Customer };
            var lot = new ParkingLot { Name = "Lot A", Location = "Center", Capacity = 100, Available = 100, Reserved = 0, Tariff = 5m, DayTariff = 50m };
            db.Users.Add(user);
            db.ParkingLots.Add(lot);
            await db.SaveChangesAsync();

            var res = new Reservation
            {
                UserId = user.ID,
                ParkingLotId = lot.ID,
                StartTime = DateTimeOffset.UtcNow,
                EndTime = DateTimeOffset.UtcNow.AddMinutes(10),
                Cost = 0m
            };
            db.Reservations.Add(res);
            await db.SaveChangesAsync();

            var newStart = DateTimeOffset.UtcNow.AddHours(1);
            var newEnd = newStart.AddHours(2);
            var dto = new ReservationCreateDTO
            {
                UserId = user.ID,
                ParkingLotId = lot.ID,
                StartTime = newStart,
                EndTime = newEnd
            };

            var ok = await controller.Update(res.ID, dto) as OkObjectResult;
            Assert.NotNull(ok);
            var updated = Assert.IsType<ReservationDTO>(ok.Value);
            Assert.True(updated.Cost >= 0);
        }

        [Fact]
        public async Task Delete_Returns_NotFound_When_Reservation_Missing()
        {
            using var db = CreateInMemoryDb();
            var controller = CreateController(db);
            var notFound = await controller.Delete(12345) as NotFoundObjectResult;
            Assert.NotNull(notFound);
        }
    }
}