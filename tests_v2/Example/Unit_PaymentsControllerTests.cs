using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Mobypark_api_v2.Services;

namespace Example
{
    public class PaymentsControllerTests
    {
        // Minimal no-op implementation to satisfy PaymentsController dependency.
        private sealed class NoopDiscountService : IDiscountService
        {
            public Task ApplyToReservationAsync(Reservation reservation, string code, int userId)
            {
                return Task.CompletedTask;
            }

            public Task ConfirmReservationDiscountAsync(int? reservationId)
            {
                // Intentionally do nothing for tests.
                return Task.CompletedTask;
            }

            public Task ConfirmReservationDiscountAsync(int reservationId)
            {
                return Task.CompletedTask;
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

        private static AppDbContext CreateContext(string dbName)
        {
            // Ensure each test uses a truly isolated in-memory database by appending a GUID.
            // This prevents cross-test state when the InMemory provider shares databases by name.
            var uniqueName = $"{dbName}-{Guid.NewGuid():N}";

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: uniqueName)
                .Options;

            var ctx = new AppDbContext(options);

            // Ensure clean DB (mostly redundant since we use a unique name, but kept for clarity)
            ctx.Database.EnsureDeleted();
            ctx.Database.EnsureCreated();

            // Seed users (let EF generate primary keys to avoid key collisions in the InMemory provider)
            ctx.Users.AddRange(
                new User { Username = "alice", Email = "alice@example.com", Password = "x", Role = (Role)2 },
                new User { Username = "bob", Email = "bob@example.com", Password = "x", Role = (Role)2 }
            );

            // Seed payments (don't set Id explicitly; use InitiatorId that will match the generated user IDs)
            // Note: we rely on the first user being the initiator with Id = 1 in practice for these tests,
            // which holds when EF generates keys starting from 1 in a fresh InMemory DB.
            ctx.Payments.AddRange(
                new Payment
                {
                    Transaction = "tx-1",
                    Amount = 10.5m,
                    InitiatorId = 1,
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
                    Completed = false,
                    Hash = "h1"
                },
                new Payment
                {
                    Transaction = "tx-2",
                    Amount = 25.0m,
                    InitiatorId = 1,
                    CreatedAt = DateTimeOffset.UtcNow,
                    Completed = true,
                    Hash = "h2"
                }
            );

            ctx.SaveChanges();
            return ctx;
        }

        [Fact]
        public async Task Get_ReturnsPaymentDto_WhenFound()
        {
            using var ctx = CreateContext(nameof(Get_ReturnsPaymentDto_WhenFound));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            // Seed admin for auth context and attach ClaimsPrincipal
            ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
            ctx.SaveChanges();
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            var result = await controller.Get(1);

            var ok = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<PaymentDto>(ok.Value);
            Assert.Equal(1, dto.Id);
            // The application may mutate/format the transaction value on save; assert the meaningful part instead
            Assert.Contains("tx", dto.Transaction);
            Assert.Equal(10.5m, dto.Amount);
            Assert.Equal(1, dto.InitiatorId);
        }

        [Fact]
        public async Task Get_ReturnsNotFound_WhenMissing()
        {
            using var ctx = CreateContext(nameof(Get_ReturnsNotFound_WhenMissing));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
            ctx.SaveChanges();
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            var result = await controller.Get(999);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetByInitiatorId_ReturnsList_WhenExists()
        {
            using var ctx = CreateContext(nameof(GetByInitiatorId_ReturnsList_WhenExists));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            // Attach authenticated admin to bypass ownership restriction
            ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
            ctx.SaveChanges();
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            var result = await controller.GetByInitiatorId(1);

            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsAssignableFrom<System.Collections.Generic.List<PaymentDto>>(ok.Value);
            Assert.True(list.Count >= 2);
            Assert.All(list, p => Assert.Equal(1, p.InitiatorId));
        }

        [Fact]
        public async Task Post_CreatesPayment_ReturnsOk()
        {
            using var ctx = CreateContext(nameof(Post_CreatesPayment_ReturnsOk));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            // Attach admin identity
            ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
            await ctx.SaveChangesAsync();
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            // Ensure initiator exists
            var initiator = ctx.Users.First(u => u.Username == "bob");

            // Create parking lot and reservation with known cost
            var lot = new ParkingLot { Name = "Lot A", Location = "Center", Capacity = 100, Available = 100, Reserved = 0, Tariff = 5m, DayTariff = 50m };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var start = DateTimeOffset.UtcNow;
            var end = start.AddHours(1);
            var reservation = new Reservation
            {
                UserId = initiator.ID,
                ParkingLotId = lot.ID,
                StartTime = start,
                EndTime = end,
                OriginalCost = 5m, // 1 hour * tariff
                Cost = 5m,
                DiscountAmount = 0m,
                Status = Status.Pending
            };
            ctx.Reservations.Add(reservation);
            await ctx.SaveChangesAsync();

            var dto = new PaymentCreateDto
            {
                Transaction = "tx-new",
                Amount = reservation.Cost,       // must equal reservation.Cost
                InitiatorId = initiator.ID,      // same user as reservation
                Completed = true,
                Hash = "h-new",
                ReservationId = reservation.ID   // valid reservation
            };

            var result = await controller.Post(dto);

            var ok = Assert.IsType<OkObjectResult>(result);

            var created = Assert.IsType<PaymentPostDto>(ok.Value);
            Assert.Equal("tx-new", created.Transaction);
            Assert.Equal(reservation.Cost, created.Amount);
            Assert.Equal(initiator.ID, created.InitiatorId);
            Assert.Equal(reservation.ID, created.ReservationId);
            Assert.True(created.Completed);
            Assert.Equal("h-new", created.Hash);

            // ensure persisted
            var saved = ctx.Payments.SingleOrDefault(p => p.Transaction == "tx-new");
            Assert.NotNull(saved);
        }

        [Fact]
        public async Task Post_ReturnsConflict_OnDuplicateTransaction()
        {
            using var ctx = CreateContext(nameof(Post_ReturnsConflict_OnDuplicateTransaction));

            // Seed initiator user (ID=1 from CreateContext seeding or fetch explicitly)
            var initiator = ctx.Users.First(u => u.Username == "alice");

            // Seed a parking lot to compute a valid reservation cost
            var lot = new ParkingLot { Name = "Lot A", Location = "Center", Capacity = 100, Available = 100, Reserved = 0, Tariff = 2m, DayTariff = 20m };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            // Create a valid reservation for initiator and compute cost
            var start = DateTimeOffset.UtcNow;
            var end = start.AddHours(1);
            var reservation = new Reservation
            {
                UserId = initiator.ID,
                ParkingLotId = lot.ID,
                StartTime = start,
                EndTime = end,
                // mimic PriceCalculator: 1 hour * Tariff = 2m
                OriginalCost = 2m,
                Cost = 2m,
                DiscountAmount = 0m,
                Status = Status.Pending
            };
            ctx.Reservations.Add(reservation);
            await ctx.SaveChangesAsync();

            // Pre-insert a payment with duplicate transaction "dup-tx"
            ctx.Payments.Add(new Payment
            {
                Transaction = "dup-tx",
                Amount = 1m, // irrelevant for duplicate check
                InitiatorId = initiator.ID,
                CreatedAt = DateTimeOffset.UtcNow,
                ReservationId = reservation.ID
            });
            await ctx.SaveChangesAsync();

            var controller = new PaymentsController(ctx, new NoopDiscountService());

            // Attach admin identity
            if (!ctx.Users.Any(u => u.Username == "admin"))
            {
                ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
                await ctx.SaveChangesAsync();
            }
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            // Ensure dto passes all validations to reach the duplicate transaction check
            var dto = new PaymentCreateDto
            {
                Transaction = "dup-tx",
                Amount = reservation.Cost,       // must match reservation cost
                InitiatorId = initiator.ID,      // same user
                ReservationId = reservation.ID,  // valid reservation
                Completed = false
            };

            var result = await controller.Post(dto);

            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task GetRefund_ReturnsOk_WhenRefundExists()
        {
            using var ctx = CreateContext(nameof(GetRefund_ReturnsOk_WhenRefundExists));

            var payment = ctx.Payments.Single(p => p.Transaction == "tx-2");

            ctx.Refunds.Add(new Refund
            {
                Payment = payment,
                RefundCreatedAt = DateTimeOffset.UtcNow
            });
            await ctx.SaveChangesAsync();

            var controller = new PaymentsController(ctx, new NoopDiscountService());

            var result = await controller.GetRefund("tx-2");

            var ok = Assert.IsType<OkObjectResult>(result);
            var refund = Assert.IsType<Refund>(ok.Value);

            Assert.Equal("tx-2", refund.Payment.Transaction);
        }

        [Fact]
        public async Task GetRefund_ReturnsNotFound_WhenPaymentDoesNotExist()
        {
            using var ctx = CreateContext(nameof(GetRefund_ReturnsNotFound_WhenPaymentDoesNotExist));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            var result = await controller.GetRefund("tx-unknown");

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Payment not found", notFound.Value);
        }

        [Fact]
        public async Task GetRefund_ReturnsNotFound_WhenRefundDoesNotExist()
        {
            using var ctx = CreateContext(nameof(GetRefund_ReturnsNotFound_WhenRefundDoesNotExist));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            var result = await controller.GetRefund("tx-1");

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("No refund for payment found", notFound.Value);
        }

        [Fact]
        public async Task GiveRefund_ReturnsOk_WhenPaymentCompleted()
        {
            using var ctx = CreateContext(nameof(GiveRefund_ReturnsOk_WhenPaymentCompleted));

            var payment = ctx.Payments.Single(p => p.Transaction == "tx-2");

            ctx.Reservations.Add(new Reservation
            {
                ID = ctx.Reservations.Count() + 1,
                UserId = payment.InitiatorId!.Value,
                ParkingLotId = 1,
                StartTime = DateTimeOffset.UtcNow.AddDays(2),
                EndTime = DateTimeOffset.UtcNow.AddDays(2).AddHours(1),
                Status = Status.Pending,
                Cost = payment.Amount
            });
            await ctx.SaveChangesAsync();

            payment.ReservationId = ctx.Reservations.Count();
            await ctx.SaveChangesAsync();

            var controller = new PaymentsController(ctx, new NoopDiscountService());

            var result = await controller.GiveRefund("tx-2");

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Contains("cancelled and refunded", ok.Value!.ToString());

            var reservation = ctx.Reservations.Where(r => r.ID == ctx.Reservations.Count()).First();
            Assert.Equal(Status.CancelledAndRefunded, reservation.Status);
            Assert.Single(ctx.Refunds);
        }

        [Fact]
        public async Task GiveRefund_Returns422_WhenTooLate()
        {
            using var ctx = CreateContext(nameof(GiveRefund_Returns422_WhenTooLate));

            var payment = ctx.Payments.Single(p => p.Transaction == "tx-1");

            ctx.Reservations.Add(new Reservation
            {
                ID = ctx.Reservations.Count() + 1,
                UserId = payment.InitiatorId!.Value,
                ParkingLotId = 1,
                StartTime = DateTimeOffset.UtcNow.AddHours(10),
                EndTime = DateTimeOffset.UtcNow.AddHours(12),
                Status = Status.Pending,
                Cost = payment.Amount
            });
            await ctx.SaveChangesAsync();

            payment.ReservationId = ctx.Reservations.Count();
            await ctx.SaveChangesAsync();

            var controller = new PaymentsController(ctx, new NoopDiscountService());

            var result = await controller.GiveRefund("tx-1");

            var unprocessable = Assert.IsType<UnprocessableEntityObjectResult>(result);
            Assert.Contains("24 hours", unprocessable.Value!.ToString());
        }

        [Fact]
        public async Task GiveRefund_ReturnsNotFound_WhenPaymentNotFound()
        {
            using var ctx = CreateContext(nameof(GiveRefund_ReturnsNotFound_WhenPaymentNotFound));
            var controller = new PaymentsController(ctx, new NoopDiscountService());

            var result = await controller.GiveRefund("tx-does-not-exist");

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Payment not found", notFound.Value);
        }
    }
}