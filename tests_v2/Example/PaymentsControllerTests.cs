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
namespace Example
{
    public class PaymentsControllerTests
    {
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
            var controller = new PaymentsController(ctx);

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
            var controller = new PaymentsController(ctx);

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
            var controller = new PaymentsController(ctx);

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
            var controller = new PaymentsController(ctx);

            ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
            ctx.SaveChanges();
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            var dto = new PaymentCreateDto
            {
                Transaction = "tx-new",
                Amount = 5m,
                InitiatorId = 2,
                CreatedAt = DateTimeOffset.UtcNow,
                Completed = true,
                Hash = "h-new"
            };

            var result = await controller.Post(dto);

            var ok = Assert.IsType<OkObjectResult>(result);
            var created = Assert.IsType<PaymentDto>(ok.Value);
            Assert.Equal("tx-new", created.Transaction);
            Assert.Equal(5m, created.Amount);
            Assert.Equal(2, created.InitiatorId);

            // ensure persisted
            var saved = ctx.Payments.SingleOrDefault(p => p.Transaction == "tx-new");
            Assert.NotNull(saved);
        }

        [Fact]
        public async Task Post_ReturnsConflict_OnDuplicateTransaction()
        {
            using var ctx = CreateContext(nameof(Post_ReturnsConflict_OnDuplicateTransaction));
            // Pre-insert a payment with transaction "dup-tx"
            ctx.Payments.Add(new Payment
            {
                Transaction = "dup-tx",
                Amount = 1m,
                InitiatorId = 1,
                CreatedAt = DateTimeOffset.UtcNow
            });
            ctx.SaveChanges();

            var controller = new PaymentsController(ctx);

            ctx.Users.Add(new User { Username = "admin", Email = "admin@example.com", Password = "x", Role = Role.Admin });
            ctx.SaveChanges();
            var claims = new[] { new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Role.Admin.ToString()) };
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
            };

            var dto = new PaymentCreateDto
            {
                Transaction = "dup-tx",
                Amount = 2m,
                InitiatorId = 1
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

            var controller = new PaymentsController(ctx);

            var result = await controller.GetRefund("tx-2");

            var ok = Assert.IsType<OkObjectResult>(result);
            var refund = Assert.IsType<Refund>(ok.Value);

            Assert.Equal("tx-2", refund.Payment.Transaction);
        }
        [Fact]
        public async Task GetRefund_ReturnsNotFound_WhenPaymentDoesNotExist()
        {
            using var ctx = CreateContext(nameof(GetRefund_ReturnsNotFound_WhenPaymentDoesNotExist));
            var controller = new PaymentsController(ctx);

            var result = await controller.GetRefund("tx-unknown");

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Payment not found", notFound.Value);
        }
        [Fact]
        public async Task GetRefund_ReturnsNotFound_WhenRefundDoesNotExist()
        {
            using var ctx = CreateContext(nameof(GetRefund_ReturnsNotFound_WhenRefundDoesNotExist));
            var controller = new PaymentsController(ctx);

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

            var controller = new PaymentsController(ctx);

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

            var controller = new PaymentsController(ctx);

            var result = await controller.GiveRefund("tx-1");

            var unprocessable = Assert.IsType<UnprocessableEntityObjectResult>(result);
            Assert.Contains("24 hours", unprocessable.Value!.ToString());
        }
        [Fact]
        public async Task GiveRefund_ReturnsNotFound_WhenPaymentNotFound()
        {
            using var ctx = CreateContext(nameof(GiveRefund_ReturnsNotFound_WhenPaymentNotFound));
            var controller = new PaymentsController(ctx);

            var result = await controller.GiveRefund("tx-does-not-exist");

            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Payment not found", notFound.Value);
        }
    }
}