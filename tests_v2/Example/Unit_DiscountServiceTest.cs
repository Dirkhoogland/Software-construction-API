using System;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services;

namespace Example
{
    public class Unit_DiscountServiceTest
    {
        private sealed class TestDb : IAsyncDisposable
        {
            public SqliteConnection Connection { get; }
            public AppDbContext Db { get; }

            public TestDb()
            {
                Connection = new SqliteConnection("DataSource=:memory:");
                Connection.Open();

                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlite(Connection)
                    .Options;

                Db = new AppDbContext(options);
                Db.Database.EnsureCreated();
            }

            public async ValueTask DisposeAsync()
            {
                await Db.DisposeAsync();
                Connection.Close();
                Connection.Dispose();
                try { SqliteConnection.ClearAllPools(); } catch { }
            }
        }

        private static DiscountService CreateService(AppDbContext db)
        {
            var logger = new Mock<ILogger<DiscountService>>().Object;
            return new DiscountService(db, logger);
        }

        private static async Task SeedUserAndLotAsync(AppDbContext db, int userId, int parkingLotId)
        {
            db.Users.Add(new User { ID = userId, Username = $"u{userId}", Email = $"u{userId}@example.com", Password = "x", Role = Role.Customer });
            db.ParkingLots.Add(new ParkingLot { ID = parkingLotId, Name = $"lot{parkingLotId}", Location = "x", Capacity = 100, Available = 100, Tariff = 5m, DayTariff = 20m });
            await db.SaveChangesAsync();
        }

        private static DiscountCode CreateBaseValidCode(string code, DiscountType type, decimal value)
        {
            return new DiscountCode
            {
                Code = code,
                Type = type,
                Value = value,
                IsActive = true,
                ValidFrom = DateTimeOffset.UtcNow.AddDays(-1),
                ValidTo = DateTimeOffset.UtcNow.AddDays(1)
            };
        }

        private static Reservation CreateReservation(int reservationId, int userId, int parkingLotId, DateTimeOffset startUtc, DateTimeOffset endUtc, decimal cost)
        {
            return new Reservation
            {
                ID = reservationId,
                UserId = userId,
                ParkingLotId = parkingLotId,
                StartTime = startUtc,
                EndTime = endUtc,
                Cost = cost,
                OriginalCost = null
            };
        }

        [Fact]
        public async Task ValidateAsync_WhenCodeMissing_ReturnsInvalidAndKeepsOriginalAmount()
        {
            await using var tdb = new TestDb();
            var svc = CreateService(tdb.Db);

            var original = 12.34m;
            var res = await svc.ValidateAsync("   ", userId: 100, parkingLotId: 200, startUtc: DateTimeOffset.UtcNow, endUtc: DateTimeOffset.UtcNow.AddHours(1), originalAmount: original);

            Assert.False(res.IsValid);
            Assert.Equal("Missing discount code", res.Error);
            Assert.Equal(0m, res.DiscountAmount);
            Assert.Equal(original, res.FinalAmount);
        }

        [Fact]
        public async Task ValidateAsync_WhenCodeUnknown_ReturnsInvalidAndKeepsOriginalAmount()
        {
            await using var tdb = new TestDb();
            var svc = CreateService(tdb.Db);

            var original = 10m;
            var res = await svc.ValidateAsync("NOPE", userId: 100, parkingLotId: 200, startUtc: DateTimeOffset.UtcNow, endUtc: DateTimeOffset.UtcNow.AddHours(1), originalAmount: original);

            Assert.False(res.IsValid);
            Assert.Equal("Invalid discount code", res.Error);
            Assert.Equal(0m, res.DiscountAmount);
            Assert.Equal(original, res.FinalAmount);
        }

        [Fact]
        public async Task ValidateAsync_WhenInactive_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("INACTIVE", DiscountType.Percentage, 10m);
            code.IsActive = false;
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("inactive", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code is inactive", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenNotYetActive_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("FUTURE", DiscountType.Percentage, 10m);
            code.ValidFrom = DateTimeOffset.UtcNow.AddHours(2);
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("FUTURE", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code is not active yet", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenExpired_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("EXPIRED", DiscountType.Percentage, 10m);
            code.ValidTo = DateTimeOffset.UtcNow.AddMinutes(-1);
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("EXPIRED", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code has expired", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenMaxTotalUsesReached_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("LIMIT", DiscountType.FixedAmount, 5m);
            code.MaxTotalUses = 1;
            code.TotalUses = 1;
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("LIMIT", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code usage limit reached", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenMaxUsesPerUserReached_IgnoresRevertedUsages()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(1);
            var reservation1 = CreateReservation(300, 100, 200, start, end, 20m);
            var reservation2 = CreateReservation(301, 100, 200, start, end, 20m);
            tdb.Db.Reservations.AddRange(reservation1, reservation2);

            var code = CreateBaseValidCode("PERUSER", DiscountType.FixedAmount, 5m);
            code.MaxUsesPerUser = 1;
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            // One reverted usage should not count
            tdb.Db.DiscountUsages.Add(new DiscountUsage
            {
                DiscountCodeId = code.Id,
                UserId = 100,
                ReservationId = 300,
                Status = DiscountUsageStatus.Reverted,
                OriginalAmount = 20m,
                DiscountAmount = 5m,
                FinalAmount = 15m
            });
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var ok = await svc.ValidateAsync("PERUSER", 100, 200, start, end, 20m);
            Assert.True(ok.IsValid);

            // Add one non-reverted usage -> now should hit per-user limit
            tdb.Db.DiscountUsages.Add(new DiscountUsage
            {
                DiscountCodeId = code.Id,
                UserId = 100,
                ReservationId = 301,
                Status = DiscountUsageStatus.Confirmed,
                OriginalAmount = 20m,
                DiscountAmount = 5m,
                FinalAmount = 15m
            });
            await tdb.Db.SaveChangesAsync();

            var blocked = await svc.ValidateAsync("PERUSER", 100, 200, start, end, 20m);
            Assert.False(blocked.IsValid);
            Assert.Equal("Discount code per-user limit reached", blocked.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenParkingLotNotAllowed_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);
            await SeedUserAndLotAsync(tdb.Db, userId: 101, parkingLotId: 201);

            var code = CreateBaseValidCode("LOTLOCK", DiscountType.FixedAmount, 5m);
            code.AllowedParkingLots.Add(new DiscountCodeParkingLot { ParkingLotId = 201 });
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("LOTLOCK", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code not valid for this location", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenUserNotAllowed_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);
            await SeedUserAndLotAsync(tdb.Db, userId: 101, parkingLotId: 201);

            var code = CreateBaseValidCode("USERLOCK", DiscountType.FixedAmount, 5m);
            code.AllowedUsers.Add(new DiscountCodeAllowedUser { UserId = 101 });
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("USERLOCK", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code not valid for this user", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenOutsideDailyWindow_ReturnsInvalid()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("WINDOW", DiscountType.FixedAmount, 5m);
            code.DailyWindowStart = new TimeSpan(9, 0, 0);
            code.DailyWindowEnd = new TimeSpan(17, 0, 0);
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var start = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(8), TimeSpan.Zero);
            var end = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(10), TimeSpan.Zero);

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("WINDOW", 100, 200, start, end, 50m);

            Assert.False(res.IsValid);
            Assert.Equal("Discount code not valid for this time window", res.Error);
        }

        [Fact]
        public async Task ValidateAsync_WhenPercentageDiscount_ReturnsRoundedDiscountAndFinalAmount_AndNormalizesCode()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("SAVE10", DiscountType.Percentage, 10m);
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);

            // 10.05 * 10% = 1.005 -> rounds away from zero => 1.01
            var original = 10.05m;
            var res = await svc.ValidateAsync("  save10  ", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), original);

            Assert.True(res.IsValid);
            Assert.Null(res.Error);
            Assert.Equal(1.01m, res.DiscountAmount);
            Assert.Equal(9.04m, res.FinalAmount);
        }

        [Fact]
        public async Task ValidateAsync_WhenFixedDiscountExceedsOriginal_CapsAtOriginal_AndFinalIsZero()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("BIG", DiscountType.FixedAmount, 50m);
            tdb.Db.DiscountCodes.Add(code);
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            var res = await svc.ValidateAsync("BIG", 100, 200, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 12.34m);

            Assert.True(res.IsValid);
            Assert.Equal(12.34m, res.DiscountAmount);
            Assert.Equal(0m, res.FinalAmount);
        }

        [Fact]
        public async Task ApplyToReservationAsync_WhenValid_SetsReservationAndCreatesUsageAndIncrementsTotals()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("APPLY", DiscountType.FixedAmount, 5m);
            tdb.Db.DiscountCodes.Add(code);

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(2);
            var reservation = CreateReservation(reservationId: 300, userId: 100, parkingLotId: 200, startUtc: start, endUtc: end, cost: 20m);
            tdb.Db.Reservations.Add(reservation);
            await tdb.Db.SaveChangesAsync();

            // Fetch tracked entity (like controllers do)
            var tracked = await tdb.Db.Reservations.FirstAsync(r => r.ID == 300);

            var svc = CreateService(tdb.Db);
            await svc.ApplyToReservationAsync(tracked, "  apply ", userId: 100);

            Assert.Equal(code.Id, tracked.DiscountCodeId);
            Assert.Equal(5m, tracked.DiscountAmount);
            Assert.Equal(15m, tracked.Cost);

            var usage = await tdb.Db.DiscountUsages.FirstOrDefaultAsync(u => u.ReservationId == 300);
            Assert.NotNull(usage);
            Assert.Equal(DiscountUsageStatus.Reserved, usage!.Status);
            Assert.Equal(20m, usage.OriginalAmount);
            Assert.Equal(5m, usage.DiscountAmount);
            Assert.Equal(15m, usage.FinalAmount);

            var refreshedCode = await tdb.Db.DiscountCodes.FirstAsync(d => d.Id == code.Id);
            Assert.Equal(1, refreshedCode.TotalUses);
            Assert.Equal(5m, refreshedCode.TotalDiscountedAmount);
        }

        [Fact]
        public async Task ApplyToReservationAsync_WhenInvalid_ThrowsAndDoesNotCreateUsage()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(2);
            var reservation = CreateReservation(reservationId: 300, userId: 100, parkingLotId: 200, startUtc: start, endUtc: end, cost: 20m);
            tdb.Db.Reservations.Add(reservation);
            await tdb.Db.SaveChangesAsync();

            var tracked = await tdb.Db.Reservations.FirstAsync(r => r.ID == 300);
            var svc = CreateService(tdb.Db);

            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.ApplyToReservationAsync(tracked, "NOPE", userId: 100));

            var usage = await tdb.Db.DiscountUsages.FirstOrDefaultAsync(u => u.ReservationId == 300);
            Assert.Null(usage);
            Assert.Null(tracked.DiscountCodeId);
            Assert.Equal(0m, tracked.DiscountAmount);
            Assert.Equal(20m, tracked.Cost);
        }

        [Fact]
        public async Task ConfirmReservationDiscountAsync_WhenReservedUsageExists_SetsConfirmed()
        {
            await using var tdb = new TestDb();
            await SeedUserAndLotAsync(tdb.Db, userId: 100, parkingLotId: 200);

            var code = CreateBaseValidCode("CONFIRM", DiscountType.FixedAmount, 5m);
            tdb.Db.DiscountCodes.Add(code);

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(1);
            var reservation = CreateReservation(reservationId: 300, userId: 100, parkingLotId: 200, startUtc: start, endUtc: end, cost: 20m);
            tdb.Db.Reservations.Add(reservation);
            await tdb.Db.SaveChangesAsync();

            tdb.Db.DiscountUsages.Add(new DiscountUsage
            {
                DiscountCodeId = code.Id,
                UserId = 100,
                ReservationId = 300,
                Status = DiscountUsageStatus.Reserved,
                OriginalAmount = 20m,
                DiscountAmount = 5m,
                FinalAmount = 15m
            });
            await tdb.Db.SaveChangesAsync();

            var svc = CreateService(tdb.Db);
            await svc.ConfirmReservationDiscountAsync(300);

            var usage = await tdb.Db.DiscountUsages.FirstAsync(u => u.ReservationId == 300);
            Assert.Equal(DiscountUsageStatus.Confirmed, usage.Status);
            Assert.NotNull(usage.ConfirmedAt);
        }

        [Fact]
        public async Task ConfirmReservationDiscountAsync_WhenNoUsage_DoesNothing()
        {
            await using var tdb = new TestDb();
            var svc = CreateService(tdb.Db);

            await svc.ConfirmReservationDiscountAsync(999);

            var count = await tdb.Db.DiscountUsages.CountAsync();
            Assert.Equal(0, count);
        }
    }
}

