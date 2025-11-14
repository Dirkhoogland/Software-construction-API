using Xunit;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using FluentAssertions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.AspNetCore.Http.HttpResults;


namespace Example
{
    public class VehicleControllerTests
    {
        private readonly AppDbContext _context;
        private readonly VehicleController _controller;

        public VehicleControllerTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);
            _controller = new VehicleController(_context);
        }
                [Fact]
        public async Task Valid_Plate_Testing()
        {
            User Example = new User() { Username = "John", Email = "Jonh@hotmail.com", Password = "Pass123", Role="User", Payments = [] };
            _context.Users.Add(Example);
            await _context.SaveChangesAsync();

            // Arrange
            var validPlates = new[]
            {
                "AB-12-34",   // XX-99-99
                "12-AB-34",   // 99-XX-99
                "AB-12-CD",   // XX-99-XX
                "A-123-BC",   // X-999-XX
                "12-AB-CD",   // 99-XX-XX
                "ABC-12-D"    // XXX-99-X
            };

            // Act + Assert
            foreach (var plate in validPlates)
            {
                var vehicle = new Vehicle
                {
                    UserId = 1,
                    LicensePlate = plate, // IMPORTENT PART
                    Make = "Toyota",
                    Model = "Corolla",
                    Color = "Blue",
                    Year = 2025,
                    CreatedAt = DateTime.UtcNow
                };
                var result = await _controller.NewVehicle(vehicle);
                var response = result as ObjectResult;

                Assert.Equal(201, response.StatusCode);
                Assert.IsType(typeof(Vehicle), response.Value);
                Vehicle car = response.Value as Vehicle;
                Assert.Equal(car.LicensePlate, plate);
            }
        }
        [Fact]
        public async Task InValid_Plate_Testing()
        {
            User Example = new User() { Username = "John", Email = "Jonh@hotmail.com", Password = "Pass123", Role="User", Payments = [] };
            _context.Users.Add(Example);
            await _context.SaveChangesAsync();

            // Arrange
            var invalidPlates = new[]
            {
                "",               // empty
                "  ",             // whitespace
                "1234-AB",        // wrong pattern
                "AB1234",         // missing hyphens
                "AB-CD-12-3",     // too long
                "AA-00-AA",       // zeros not allowed in that way
                "QQ-12-AA",       // invalid letter Q
                "AB-12-CQ",       // invalid letters combined
                "12-34-56",       // only digits
                "A-1-B"           // too short
            };

            // Act + Assert
            foreach (var plate in invalidPlates)
            {
                var vehicle = new Vehicle
                {
                    UserId = 1,
                    LicensePlate = plate, // IMPORTENT PART
                    Make = "Toyota",
                    Model = "Corolla",
                    Color = "Blue",
                    Year = 2025,
                    CreatedAt = DateTime.UtcNow
                };
                var result = await _controller.NewVehicle(vehicle);
                var response = result as ObjectResult;

                Assert.Equal(400, response.StatusCode);
                Assert.False(response.Value.ToString().Contains($"User with ID: {vehicle.UserId} does not exist"));
                Assert.True(response.Value.ToString().Contains($"Not a valid License Plate format."));
            }
        }
        [Fact]
        public async Task NewVehicle_AddVehicles_Count()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                var result = await _controller.NewVehicle(car);
                var response = result as ObjectResult;
            }

            Assert.Equal(4, _context.Vehicles.Count());
        }
        [Fact]
        public async Task DeleteVehicle_CleanUp_db()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            User Bowser = new User() { Username = "Bowser", Email = "Nitendo@EvilMark.com", Password = "Peaches", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);
            _context.Users.Add(Bowser);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            Assert.Equal(4, _context.Vehicles.Count());

            for (int toDelete = 1; toDelete < 5; toDelete++)
            {
                await _controller.DeleteVehicle(toDelete);
            }

            Assert.Equal(0, _context.Vehicles.Count());
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User1_Count()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            var result = await _controller.GetByUserId(1) as ObjectResult; // Mario's car
            Vehicle[] mario_cars = result.Value as Vehicle[];
            Assert.Equal(3, mario_cars.Length);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User2_Count()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            var result = await _controller.GetByUserId(2) as ObjectResult; // Luigi's car
            Vehicle[] luigi_cars = result.Value as Vehicle[];
            Assert.Equal(1, luigi_cars.Length);
        }
        [Fact]
        public async Task DeleteVehicle_RemovesFromDatabase()
        {
            // Arrange
            var car = new Vehicle()
            {
                ID = 10,
                UserId = 5,
                LicensePlate = "TEMPDEL",
                Make = "Test",
                Model = "DeleteMe",
                Color = "Gray",
                Year = 2020,
                CreatedAt = DateTime.UtcNow
            };
            _context.Vehicles.Add(car);
            await _context.SaveChangesAsync();

            Assert.True(_context.Vehicles.Any(v => v.ID == 10));

            // Act
            await _controller.DeleteVehicle(10);

            // Assert
            Assert.False(_context.Vehicles.Any(v => v.ID == 10));
        }
    }
}
