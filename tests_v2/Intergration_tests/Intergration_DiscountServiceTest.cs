using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services;
using Xunit;

namespace Intergration_tests
{
    public sealed class Intergration_DiscountServiceTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public Intergration_DiscountServiceTest(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ValidateAsync_InactiveCode_ReturnsInvalid()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var service = scope.ServiceProvider.GetRequiredService<IDiscountService>();

            var user = new User
            {
                Username = $"u{Guid.NewGuid():N}"[..10],
                Email = $"u{Guid.NewGuid():N}"[..8] + "@example.com",
                Password = "pw",
                Role = Role.Customer
            };

            var lot = new ParkingLot
            {
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 10m,
                DayTariff = 100m
            };

            var code = new DiscountCode
            {
                Code = ("INACTIVE" + Guid.NewGuid().ToString("N")[..6]).ToUpperInvariant(),
                Type = DiscountType.Percentage,
                Value = 10m,
                ValidFrom = DateTimeOffset.UtcNow.AddDays(-1),
                IsActive = false
            };

            db.Users.Add(user);
            db.ParkingLots.Add(lot);
            db.DiscountCodes.Add(code);
            await db.SaveChangesAsync();

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(1);
            var original = 50m;

            var result = await service.ValidateAsync(code.Code, user.ID, lot.ID, start, end, original);
            result.IsValid.Should().BeFalse();
            result.Error.Should().Be("Discount code is inactive");
            result.DiscountAmount.Should().Be(0m);
            result.FinalAmount.Should().Be(original);
        }

        [Fact]
        public async Task ApplyToReservationAsync_CreatesUsageAndUpdatesTotals()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var service = scope.ServiceProvider.GetRequiredService<IDiscountService>();

            decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

            var user = new User
            {
                Username = $"u{Guid.NewGuid():N}"[..10],
                Email = $"u{Guid.NewGuid():N}"[..8] + "@example.com",
                Password = "pw",
                Role = Role.Customer
            };

            var lot = new ParkingLot
            {
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 10m,
                DayTariff = 100m
            };

            var code = new DiscountCode
            {
                Code = ("SAVE" + Guid.NewGuid().ToString("N")[..6]).ToUpperInvariant(),
                Type = DiscountType.Percentage,
                Value = 10m,
                ValidFrom = DateTimeOffset.UtcNow.AddDays(-1),
                IsActive = true
            };

            db.Users.Add(user);
            db.ParkingLots.Add(lot);
            db.DiscountCodes.Add(code);
            await db.SaveChangesAsync();

            // Restrict to this user and this lot to ensure the service follows allow-lists.
            code.AllowedUsers.Add(new DiscountCodeAllowedUser { DiscountCodeId = code.Id, UserId = user.ID });
            code.AllowedParkingLots.Add(new DiscountCodeParkingLot { DiscountCodeId = code.Id, ParkingLotId = lot.ID });
            await db.SaveChangesAsync();

            var reservation = new Reservation
            {
                UserId = user.ID,
                ParkingLotId = lot.ID,
                StartTime = DateTimeOffset.UtcNow.AddHours(1),
                EndTime = DateTimeOffset.UtcNow.AddHours(2),
                Status = Status.Pending,
                OriginalCost = 50m,
                Cost = 50m
            };

            db.Reservations.Add(reservation);
            await db.SaveChangesAsync();

            var expectedDiscount = Round2(reservation.OriginalCost.Value * 0.10m);

            await service.ApplyToReservationAsync(reservation, code.Code, user.ID);

            reservation.DiscountCodeId.Should().Be(code.Id);
            reservation.DiscountAmount.Should().Be(expectedDiscount);
            reservation.Cost.Should().Be(reservation.OriginalCost.Value - expectedDiscount);

            var usage = db.DiscountUsages.Single(u => u.ReservationId == reservation.ID);
            usage.UserId.Should().Be(user.ID);
            usage.DiscountCodeId.Should().Be(code.Id);
            usage.Status.Should().Be(DiscountUsageStatus.Reserved);
            usage.DiscountAmount.Should().Be(expectedDiscount);
            usage.FinalAmount.Should().Be(reservation.Cost);

            var updatedCode = db.DiscountCodes.Single(d => d.Id == code.Id);
            updatedCode.TotalUses.Should().Be(1);
            updatedCode.TotalDiscountedAmount.Should().Be(expectedDiscount);

            await service.ConfirmReservationDiscountAsync(reservation.ID);
            var confirmedUsage = db.DiscountUsages.Single(u => u.ReservationId == reservation.ID);
            confirmedUsage.Status.Should().Be(DiscountUsageStatus.Confirmed);
            confirmedUsage.ConfirmedAt.Should().NotBeNull();
        }
    }
}
