using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Services;

namespace Example
{
    public sealed class DiscountCodesControllerTests
    {
        private sealed class StubPriceCalculator : IPriceCalculator
        {
            private readonly decimal _amount;
            public StubPriceCalculator(decimal amount) => _amount = amount;
            public PriceResult Calculate(ParkingLot lot, DateTime startedUtc, DateTime? endedUtc = null)
                => new PriceResult(_amount, BillableHours: 1, BillableDays: 0, Duration: TimeSpan.FromHours(1), IsGraceFree: false);
        }

        private sealed class CapturingDiscountService : IDiscountService
        {
            public string? LastCode { get; private set; }
            public int LastUserId { get; private set; }
            public int LastParkingLotId { get; private set; }
            public DateTimeOffset LastStart { get; private set; }
            public DateTimeOffset LastEnd { get; private set; }
            public decimal LastOriginalAmount { get; private set; }

            private readonly DiscountValidationResult _result;
            public CapturingDiscountService(DiscountValidationResult result) => _result = result;

            public Task<DiscountValidationResult> ValidateAsync(string code, int userId, int parkingLotId, DateTimeOffset startUtc, DateTimeOffset endUtc, decimal originalAmount)
            {
                LastCode = code;
                LastUserId = userId;
                LastParkingLotId = parkingLotId;
                LastStart = startUtc;
                LastEnd = endUtc;
                LastOriginalAmount = originalAmount;
                return Task.FromResult(_result);
            }

            public Task ApplyToReservationAsync(Reservation reservation, string code, int userId) => Task.CompletedTask;
            public Task ConfirmReservationDiscountAsync(int reservationId) => Task.CompletedTask;

            public Task ApplyToParkingSessionAsync(int parkingSessionId, string code, int userId, decimal originalAmount)
                => Task.CompletedTask;

            public Task ConfirmParkingSessionDiscountAsync(int parkingSessionId)
                => Task.CompletedTask;
        }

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
        public async Task Validate_ReturnsBadRequest_WhenPayloadMissing()
        {
            using var ctx = CreateContext(nameof(Validate_ReturnsBadRequest_WhenPayloadMissing));
            var controller = new DiscountCodesController(ctx,
                new CapturingDiscountService(new DiscountValidationResult(true, null, 0m, 0m)),
                new StubPriceCalculator(10m));

            AttachUser(controller, "alice", Role.Customer);
            ctx.Users.Add(new User { Username = "alice", Email = "a@a.com", Password = "x", Role = Role.Customer });
            await ctx.SaveChangesAsync();

            var result = await controller.Validate(null!);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Validate_ReturnsUnauthorized_WhenCurrentUserMissing()
        {
            using var ctx = CreateContext(nameof(Validate_ReturnsUnauthorized_WhenCurrentUserMissing));
            var controller = new DiscountCodesController(ctx,
                new CapturingDiscountService(new DiscountValidationResult(true, null, 0m, 0m)),
                new StubPriceCalculator(10m));

            // No identity attached.
            var dto = new DiscountCodesController.DiscountCodeValidateDto
            {
                Code = "SAVE10",
                ParkingLotId = 1,
                StartTime = DateTimeOffset.UtcNow,
                EndTime = DateTimeOffset.UtcNow.AddHours(1)
            };

            var result = await controller.Validate(dto);
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task Validate_NonAdmin_CannotValidateForOtherUser_ReturnsForbid()
        {
            using var ctx = CreateContext(nameof(Validate_NonAdmin_CannotValidateForOtherUser_ReturnsForbid));

            ctx.Users.Add(new User { ID = 10, Username = "alice", Email = "a@a.com", Password = "x", Role = Role.Customer });
            ctx.ParkingLots.Add(new ParkingLot { ID = 1, Name = "Lot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 5m, DayTariff = 20m });
            await ctx.SaveChangesAsync();

            var controller = new DiscountCodesController(ctx,
                new CapturingDiscountService(new DiscountValidationResult(true, null, 1m, 9m)),
                new StubPriceCalculator(10m));

            AttachUser(controller, "alice", Role.Customer);

            var dto = new DiscountCodesController.DiscountCodeValidateDto
            {
                Code = "SAVE10",
                ParkingLotId = 1,
                StartTime = DateTimeOffset.UtcNow,
                EndTime = DateTimeOffset.UtcNow.AddHours(1),
                UserId = 999 // attempt other user
            };

            var result = await controller.Validate(dto);
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Validate_CallsServiceWithCalculatedBaseCost_ReturnsOk()
        {
            using var ctx = CreateContext(nameof(Validate_CallsServiceWithCalculatedBaseCost_ReturnsOk));

            ctx.Users.Add(new User { ID = 10, Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin });
            ctx.ParkingLots.Add(new ParkingLot { ID = 5, Name = "Lot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 5m, DayTariff = 20m });
            await ctx.SaveChangesAsync();

            var expected = new DiscountValidationResult(true, null, 2m, 8m);
            var svc = new CapturingDiscountService(expected);
            var controller = new DiscountCodesController(ctx, svc, new StubPriceCalculator(10m));
            AttachUser(controller, "admin", Role.Admin);

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(2);

            var dto = new DiscountCodesController.DiscountCodeValidateDto
            {
                Code = "SAVE10",
                ParkingLotId = 5,
                StartTime = start,
                EndTime = end,
                UserId = 10
            };

            var result = await controller.Validate(dto);
            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.IsType<DiscountValidationResult>(ok.Value);

            Assert.Equal("SAVE10", svc.LastCode);
            Assert.Equal(10, svc.LastUserId);
            Assert.Equal(5, svc.LastParkingLotId);
            Assert.Equal(start, svc.LastStart);
            Assert.Equal(end, svc.LastEnd);
            Assert.Equal(10m, svc.LastOriginalAmount);
        }

        [Fact]
        public async Task GetAll_ReturnsForbid_WhenNotAdminRoleInDb()
        {
            using var ctx = CreateContext(nameof(GetAll_ReturnsForbid_WhenNotAdminRoleInDb));

            ctx.Users.Add(new User { Username = "alice", Email = "a@a.com", Password = "x", Role = Role.Customer });
            await ctx.SaveChangesAsync();

            var controller = new DiscountCodesController(ctx,
                new CapturingDiscountService(new DiscountValidationResult(true, null, 0m, 0m)),
                new StubPriceCalculator(10m));

            AttachUser(controller, "alice", Role.Customer);

            var result = await controller.GetAll();
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task Create_ReturnsConflict_WhenCodeAlreadyExists()
        {
            using var ctx = CreateContext(nameof(Create_ReturnsConflict_WhenCodeAlreadyExists));

            ctx.Users.Add(new User { Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin });
            ctx.DiscountCodes.Add(new DiscountCode
            {
                Code = "DUPLICATE",
                Type = DiscountType.Percentage,
                Value = 10m,
                IsActive = true,
                ValidFrom = DateTimeOffset.UtcNow.AddDays(-1)
            });
            await ctx.SaveChangesAsync();

            var controller = new DiscountCodesController(ctx,
                new CapturingDiscountService(new DiscountValidationResult(true, null, 0m, 0m)),
                new StubPriceCalculator(10m));

            AttachUser(controller, "admin", Role.Admin);

            var dto = new DiscountCodesController.DiscountCodeCreateDto
            {
                Code = "duplicate",
                Percentage = 10m
            };

            var result = await controller.Create(dto);
            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task Create_CreatesDiscountCode_WhenAdmin()
        {
            using var ctx = CreateContext(nameof(Create_CreatesDiscountCode_WhenAdmin));

            ctx.Users.Add(new User { ID = 1, Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin });
            ctx.ParkingLots.Add(new ParkingLot { ID = 5, Name = "Lot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 5m, DayTariff = 20m });
            ctx.Users.Add(new User { ID = 2, Username = "u2", Email = "u2@a.com", Password = "x", Role = Role.Customer });
            await ctx.SaveChangesAsync();

            var controller = new DiscountCodesController(ctx,
                new CapturingDiscountService(new DiscountValidationResult(true, null, 0m, 0m)),
                new StubPriceCalculator(10m));

            AttachUser(controller, "admin", Role.Admin);

            var dto = new DiscountCodesController.DiscountCodeCreateDto
            {
                Code = "save10",
                Percentage = 10m,
                AllowedUserIds = new List<int> { 2 },
                AllowedParkingLotIds = new List<int> { 5 }
            };

            var result = await controller.Create(dto);
            var created = Assert.IsType<CreatedAtActionResult>(result);
            var saved = Assert.IsType<DiscountCode>(created.Value);

            Assert.Equal("SAVE10", saved.Code);
            Assert.Equal(DiscountType.Percentage, saved.Type);
            Assert.Equal(10m, saved.Value);

            var inDb = ctx.DiscountCodes.Include(d => d.AllowedUsers).Include(d => d.AllowedParkingLots).Single(d => d.Id == saved.Id);
            Assert.Single(inDb.AllowedUsers);
            Assert.Single(inDb.AllowedParkingLots);
        }
    }
}
