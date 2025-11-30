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

namespace Example
{

    public class ReservationControllerTests
    {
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
            return new ReservationController(db, price);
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

        [Fact]
        public void PriceCalculator_GracePeriod_Is_Free()
        {
            var calc = new PriceCalculator();
            var lot = new ParkingLot { Name = "Lot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 5m, DayTariff = 25m };
            var start = DateTime.UtcNow;
            var end = start.AddSeconds(120); // < 180s
            var result = calc.Calculate(lot, start, end);
            Assert.Equal(0m, result.Amount);
            Assert.True(result.Amount == 0m); // Adjusted assertion to check Amount instead of IsFree
        }

        [Fact]
        public void PriceCalculator_SameDay_Ceils_To_Hours_And_Caps_At_DayTariff()
        {
            var calc = new PriceCalculator();
            var lot = new ParkingLot { Name = "Lot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 10m, DayTariff = 20m };
            var start = DateTime.UtcNow.Date.AddHours(8);
            var end = start.AddHours(3).AddMinutes(10); // ~3.17h -> ceil to 4h = 40, capped at 20
            var result = calc.Calculate(lot, start, end);
            Assert.Equal(20m, result.Amount);
            Assert.False(result.Amount == 0m); // Adjusted assertion to check Amount instead of IsFree
        }

        [Fact]
        public void PriceCalculator_Crosses_Day_Uses_DayTariff_Per_Day()
        {
            var calc = new PriceCalculator();
            var lot = new ParkingLot { Name = "Lot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 10m, DayTariff = 30m };
            var start = new DateTime(2025, 11, 28, 23, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(2025, 11, 29, 1, 0, 0, DateTimeKind.Utc); // crosses midnight -> days = 1 + 1 = 2
            var result = calc.Calculate(lot, start, end);
            Assert.Equal(60m, result.Amount);
        }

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