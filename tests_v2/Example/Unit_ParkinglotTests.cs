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
    }
}