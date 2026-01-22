using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Xunit;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System;
using System.Collections.Generic;


namespace Example
{
    // Note: Role enforcement is handled by middleware in runtime; for unit tests we attach claims directly.

    public class ParkingLotsControllerTests
    {
        private static AppDbContext CreateContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;
            return new AppDbContext(options);
        }

        private ParkingLotsController CreateController(AppDbContext ctx)
            => new ParkingLotsController(ctx);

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
        public async Task CreateParkingLot_ReturnsUnauthorized_WhenUserMissing()
        {
            var ctx = CreateContext(nameof(CreateParkingLot_ReturnsUnauthorized_WhenUserMissing));
            var controller = CreateController(ctx);

            var dto = new CreateParkingLotDto
            {
                Name = "L",
                Location = "Here",
                Capacity = 1,
                Available = 1,
                Reserved = 0,
                Tariff = 1m,
                DayTariff = 0m
            };

            var result = await controller.CreateParkingLot(dto);
            Assert.IsType<UnauthorizedResult>(result);
        }

        // Note: Role-based authorization is enforced by middleware; here we only attach claims for happy-path tests.

        [Fact]
        public async Task CreateParkingLot_Creates_WhenAdmin()
        {
            var ctx = CreateContext(nameof(CreateParkingLot_Creates_WhenAdmin));
            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var dto = new CreateParkingLotDto
            {
                Name = "NewLot",
                Location = "There",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 3.5m,
                DayTariff = 20m
            };

            var actionResult = await controller.CreateParkingLot(dto);
            var created = Assert.IsType<CreatedAtActionResult>(actionResult);
            var createdLot = Assert.IsType<ParkingLot>(created.Value);
            Assert.Equal("NewLot", createdLot.Name);

            var persisted = await ctx.ParkingLots.FindAsync(createdLot.ID);
            Assert.NotNull(persisted);
            Assert.Equal("There", persisted!.Location);
        }

        [Fact]
        public async Task CreateParkingLot_BadRequest_WhenNameMissing()
        {
            var ctx = CreateContext(nameof(CreateParkingLot_BadRequest_WhenNameMissing));
            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var dto = new CreateParkingLotDto
            {
                Name = "",
                Location = "There",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 3.5m,
                DayTariff = 20m
            };

            var result = await controller.CreateParkingLot(dto);
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            var payload = Assert.IsType<Dictionary<string, object>>(badRequest.Value);
            Assert.Equal("Missing required field: name", payload["error"]?.ToString());
        }

        [Fact]
        public async Task UpdateParkingLot_Skips_Default_Or_Zero_Fields()
        {
            var ctx = CreateContext(nameof(UpdateParkingLot_Skips_Default_Or_Zero_Fields));
            var lot = new ParkingLot
            {
                ID = 7,
                Name = "Original",
                Location = "OrigLoc",
                Capacity = 100,
                Available = 80,
                Reserved = 5,
                Tariff = 2.5m,
                DayTariff = 20m
            };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var dto = new UpdateParkingLotDto
            {
                Name = "default",   // treated as skip by controller's helper
                Location = null,    // skip
                Capacity = 0,       // skip (zero treated as omitted)
                Available = 0,      // skip
                Reserved = 0,       // skip
                Tariff = 0m,        // skip
                DayTariff = 0m      // skip
            };

            var result = await controller.UpdateParkingLot(lot.ID, dto);
            var ok = Assert.IsType<OkObjectResult>(result);
            var updated = Assert.IsType<ParkingLot>(ok.Value);

            Assert.Equal("Original", updated.Name);
            Assert.Equal("OrigLoc", updated.Location);
            Assert.Equal(100, updated.Capacity);
            Assert.Equal(80, updated.Available);
            Assert.Equal(5, updated.Reserved);
            Assert.Equal(2.5m, updated.Tariff);
            Assert.Equal(20m, updated.DayTariff);
        }

        [Fact]
        public async Task UpdateParkingLot_Treats_Na_As_Skip()
        {
            var ctx = CreateContext(nameof(UpdateParkingLot_Treats_Na_As_Skip));
            var lot = new ParkingLot
            {
                ID = 8,
                Name = "Original",
                Location = "OrigLoc",
                Capacity = 100,
                Available = 80,
                Reserved = 5,
                Tariff = 2.5m,
                DayTariff = 20m
            };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var dto = new UpdateParkingLotDto
            {
                Name = "Na"
            };

            var result = await controller.UpdateParkingLot(lot.ID, dto);
            var ok = Assert.IsType<OkObjectResult>(result);
            var updated = Assert.IsType<ParkingLot>(ok.Value);
            Assert.Equal("Original", updated.Name);
        }

        [Fact]
        public async Task UpdateParkingLot_ReturnsNotFound_WhenMissing()
        {

            var ctx = CreateContext(nameof(UpdateParkingLot_ReturnsNotFound_WhenMissing));
            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var dto = new UpdateParkingLotDto { Name = "X" };
            var result = await controller.UpdateParkingLot(9999, dto);
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task UpdateParkingLot_BadRequest_WhenEffectiveCapacityInvalid()
        {
            var ctx = CreateContext(nameof(UpdateParkingLot_BadRequest_WhenEffectiveCapacityInvalid));
            var lot = new ParkingLot
            {
                ID = 10,
                Name = "L",
                Location = "L",
                Capacity = 5,
                Available = 3,
                Reserved = 0,
                Tariff = 1m,
                DayTariff = 0m
            };
            ctx.ParkingLots.Add(lot);
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            // Provide a negative capacity (applied because it's non-zero) -> effective capacity <= 0 -> BadRequest
            var dto = new UpdateParkingLotDto { Capacity = -1 };
            var result = await controller.UpdateParkingLot(lot.ID, dto);
            Assert.IsType<BadRequestObjectResult>(result);
        }

        // Endpoint-focused tests were moved to integration to ensure middleware
        // and request pipeline behavior is covered (authorization, model binding).

        [Fact]
        public async Task GetParkingLot_ReturnsNotFound_WhenMissing()
        {
            var ctx = CreateContext(nameof(GetParkingLot_ReturnsNotFound_WhenMissing));
            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.GetParkingLot(12345);
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetParkingLot_ReturnsOk_WhenExists()
        {
            var ctx = CreateContext(nameof(GetParkingLot_ReturnsOk_WhenExists));
            ctx.ParkingLots.Add(new ParkingLot
            {
                ID = 1,
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 20m
            });
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.GetParkingLot(1);
            var ok = Assert.IsType<OkObjectResult>(result);
            var lot = Assert.IsType<ParkingLot>(ok.Value);
            Assert.Equal("Lot", lot.Name);
        }

        [Fact]
        public async Task SoftDeleteParkingLot_ReturnsUnauthorized_WhenUserMissing()
        {
            var ctx = CreateContext(nameof(SoftDeleteParkingLot_ReturnsUnauthorized_WhenUserMissing));
            ctx.ParkingLots.Add(new ParkingLot
            {
                ID = 1,
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 20m
            });
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            var result = await controller.SoftDeleteParkingLot(1);
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task SoftDeleteParkingLot_ReturnsOk_WhenAlreadyDeleted()
        {
            var ctx = CreateContext(nameof(SoftDeleteParkingLot_ReturnsOk_WhenAlreadyDeleted));
            ctx.ParkingLots.Add(new ParkingLot
            {
                ID = 1,
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 20m,
                IsDeleted = true
            });
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.SoftDeleteParkingLot(1);
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task SoftDeleteParkingLot_ReturnsConflict_WhenActiveReservationsExist()
        {
            var ctx = CreateContext(nameof(SoftDeleteParkingLot_ReturnsConflict_WhenActiveReservationsExist));

            ctx.ParkingLots.Add(new ParkingLot
            {
                ID = 1,
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 20m
            });
            ctx.Users.Add(new User { ID = 1, Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin });
            ctx.Reservations.Add(new Reservation
            {
                ID = 10,
                UserId = 1,
                ParkingLotId = 1,
                StartTime = DateTimeOffset.UtcNow.AddHours(-1),
                EndTime = DateTimeOffset.UtcNow.AddHours(1),
                Status = Status.Confirmed,
                Cost = 5m
            });
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.SoftDeleteParkingLot(1);
            var conflict = Assert.IsType<ConflictObjectResult>(result);
            Assert.NotNull(conflict.Value);
        }

        [Fact]
        public async Task SoftDeleteParkingLot_ReturnsConflict_WhenOpenSessionsExist()
        {
            var ctx = CreateContext(nameof(SoftDeleteParkingLot_ReturnsConflict_WhenOpenSessionsExist));

            ctx.ParkingLots.Add(new ParkingLot
            {
                ID = 1,
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 20m
            });
            ctx.Users.Add(new User { ID = 1, Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin });
            ctx.ParkingSessions.Add(new ParkingSession
            {
                Id = 50,
                ParkingLotId = 1,
                LicensePlate = "AA-12-BB",
                User = "admin",
                Started = DateTime.UtcNow.AddHours(-1),
                Stopped = null
            });
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.SoftDeleteParkingLot(1);
            var conflict = Assert.IsType<ConflictObjectResult>(result);
            Assert.NotNull(conflict.Value);
        }

        [Fact]
        public async Task SoftDeleteParkingLot_SetsIsDeleted_WhenNoBlockers()
        {
            var ctx = CreateContext(nameof(SoftDeleteParkingLot_SetsIsDeleted_WhenNoBlockers));

            ctx.ParkingLots.Add(new ParkingLot
            {
                ID = 1,
                Name = "Lot",
                Location = "Loc",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 2m,
                DayTariff = 20m
            });
            ctx.Users.Add(new User { ID = 1, Username = "admin", Email = "admin@a.com", Password = "x", Role = Role.Admin });
            await ctx.SaveChangesAsync();

            var controller = CreateController(ctx);
            AttachUser(controller, "admin", Role.Admin);

            var result = await controller.SoftDeleteParkingLot(1);
            Assert.IsType<OkObjectResult>(result);

            var lot = await ctx.ParkingLots.FindAsync(1);
            Assert.NotNull(lot);
            Assert.True(lot!.IsDeleted);
        }
    }
}