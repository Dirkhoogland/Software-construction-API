using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;

namespace Example
{
    public sealed class BillingControllerTests
    {
        private static AppDbContext CreateContext(string dbName)
        {
            var uniqueName = $"{dbName}-{Guid.NewGuid():N}";
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: uniqueName)
                .Options;

            // EF Core InMemory doesn't require EnsureCreated/EnsureDeleted.
            // Calling EnsureCreated triggers HasData seeding from AppDbContext,
            // which can collide with test-seeded entities (duplicate PKs).
            return new AppDbContext(options);
        }

        private static void AttachUser(ControllerBase controller, string username, Role role)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role.ToString())
            };

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
                }
            };
        }

        [Fact]
        public async Task GetByUsername_ReturnsBadRequest_WhenUsernameMissing()
        {
            using var ctx = CreateContext(nameof(GetByUsername_ReturnsBadRequest_WhenUsernameMissing));
            var logger = new Mock<ILogger<BillingController>>().Object;
            var controller = new BillingController(ctx, logger);

            var result = await controller.GetByUsername("   ");
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task GetByUsername_ReturnsUnauthorized_WhenNotLoggedIn()
        {
            using var ctx = CreateContext(nameof(GetByUsername_ReturnsUnauthorized_WhenNotLoggedIn));
            var logger = new Mock<ILogger<BillingController>>().Object;
            var controller = new BillingController(ctx, logger);

            var result = await controller.GetByUsername("alice");
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task GetByUsername_ReturnsForbid_WhenPathUsernameDoesNotMatchCurrent()
        {
            using var ctx = CreateContext(nameof(GetByUsername_ReturnsForbid_WhenPathUsernameDoesNotMatchCurrent));
            ctx.Users.Add(new User { ID = 1, Username = "alice", Email = "a@a.com", Password = "x", Role = Role.Customer });
            await ctx.SaveChangesAsync();

            var logger = new Mock<ILogger<BillingController>>().Object;
            var controller = new BillingController(ctx, logger);
            AttachUser(controller, "alice", Role.Customer);

            var result = await controller.GetByUsername("bob");
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task GetByUsername_ReturnsEmptyList_WhenNoBillingRecords()
        {
            using var ctx = CreateContext(nameof(GetByUsername_ReturnsEmptyList_WhenNoBillingRecords));
            ctx.Users.Add(new User { ID = 1, Username = "alice", Email = "a@a.com", Password = "x", Role = Role.Customer });
            await ctx.SaveChangesAsync();

            var logger = new Mock<ILogger<BillingController>>().Object;
            var controller = new BillingController(ctx, logger);
            AttachUser(controller, "alice", Role.Customer);

            var result = await controller.GetByUsername("alice");
            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsAssignableFrom<List<BillingInfoDto>>(ok.Value);
            Assert.Empty(list);
        }

        [Fact]
        public async Task GetByUsername_ReturnsBillingDtos_WhenBillingExists()
        {
            using var ctx = CreateContext(nameof(GetByUsername_ReturnsBillingDtos_WhenBillingExists));

            var user = new User { ID = 1, Username = "alice", Email = "a@a.com", Password = "x", Role = Role.Customer };
            ctx.Users.Add(user);

            var reservation = new Reservation
            {
                ID = 10,
                UserId = user.ID,
                ParkingLotId = 5,
                StartTime = DateTimeOffset.UtcNow.AddHours(1),
                EndTime = DateTimeOffset.UtcNow.AddHours(2),
                Cost = 5m
            };
            ctx.Reservations.Add(reservation);

            var payment = new Payment
            {
                Id = 100,
                Transaction = "tx-100",
                Amount = 5m,
                InitiatorId = user.ID,
                InitiatorUser = user,
                ReservationId = reservation.ID,
                CreatedAt = DateTimeOffset.UtcNow,
                Completed = true,
                Hash = "h"
            };
            ctx.Payments.Add(payment);

            ctx.BillingInformations.Add(new BillingInformation
            {
                Id = 200,
                PaymentId = payment.Id,
                Payment = payment,
                Amount = 5m,
                Date = DateTimeOffset.UtcNow,
                Method = "card",
                Issuer = "issuer",
                Bank = "bank"
            });

            await ctx.SaveChangesAsync();

            var logger = new Mock<ILogger<BillingController>>().Object;
            var controller = new BillingController(ctx, logger);
            AttachUser(controller, "alice", Role.Customer);

            var result = await controller.GetByUsername("alice");
            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsAssignableFrom<List<BillingInfoDto>>(ok.Value);

            Assert.Single(list);
            Assert.Equal(payment.Id, list[0].PaymentId);
            Assert.Equal("tx-100", list[0].Transaction);
            Assert.Equal(user.ID, list[0].InitiatorId);
            Assert.Equal("alice", list[0].InitiatorUsername);
        }

        [Fact]
        public async Task GetAll_ReturnsAllBillingDtos()
        {
            using var ctx = CreateContext(nameof(GetAll_ReturnsAllBillingDtos));

            var user = new User { ID = 1, Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin };
            ctx.Users.Add(user);

            var reservation = new Reservation
            {
                ID = 10,
                UserId = user.ID,
                ParkingLotId = 5,
                StartTime = DateTimeOffset.UtcNow.AddHours(1),
                EndTime = DateTimeOffset.UtcNow.AddHours(2),
                Cost = 5m
            };
            ctx.Reservations.Add(reservation);

            var payment = new Payment
            {
                Id = 100,
                Transaction = "tx-100",
                Amount = 5m,
                InitiatorId = user.ID,
                InitiatorUser = user,
                ReservationId = reservation.ID,
                CreatedAt = DateTimeOffset.UtcNow,
                Completed = true,
                Hash = "h"
            };
            ctx.Payments.Add(payment);

            ctx.BillingInformations.Add(new BillingInformation
            {
                Id = 200,
                PaymentId = payment.Id,
                Payment = payment,
                Amount = 5m,
                Date = DateTimeOffset.UtcNow,
                Method = "card"
            });

            await ctx.SaveChangesAsync();

            var logger = new Mock<ILogger<BillingController>>().Object;
            var controller = new BillingController(ctx, logger);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.GetAll();
            var ok = Assert.IsType<OkObjectResult>(result);
            var list = Assert.IsAssignableFrom<List<BillingInfoDto>>(ok.Value);
            Assert.Single(list);
            Assert.Equal("admin", list[0].InitiatorUsername);
        }
    }
}
