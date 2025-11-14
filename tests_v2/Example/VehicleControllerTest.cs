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
        public async Task NewVehicle_UserNotFound_StatusCode()
        {
            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "AB-91-23",
                Make = "Toyota",
                Model = "Corolla",
                Color = "Blue",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _controller.NewVehicle(vehicle);

            var response = result as ObjectResult;

            Assert.Equal(404, response.StatusCode);
        }
        [Fact]
        public async Task NewVehicle_UserNotFound_Message()
        {
            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "AB-91-23",
                Make = "Toyota",
                Model = "Corolla",
                Color = "Blue",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _controller.NewVehicle(vehicle);

            var response = result as ObjectResult;
    
            Assert.Equal($"User with ID: {vehicle.UserId} does not exist", response.Value);
        }
        [Fact]
        public async Task NewVehicle_InvalidLicensePlate()
        {
            User John = new User() { Username = "John", Email = "Jonh@hotmail.com", Password = "Pass123", Role = "User", Payments = [] };

            _context.Users.Add(John);

            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "ABCD-9-2",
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
        [Fact]
        public async Task NewVehicle_UseNotFound_and_InvalidLicensePlate_StatusCode()
        {
            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "ABCD-9-2",
                Make = "Toyota",
                Model = "Corolla",
                Color = "Blue",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _controller.NewVehicle(vehicle);

            var response = result as ObjectResult;

            Assert.Equal(400, response.StatusCode);
        }
        [Fact]
        public async Task NewVehicle_UseNotFound_and_InvalidLicensePlate_SubMessage1()
        {
            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "ABCD-9-2",
                Make = "Toyota",
                Model = "Corolla",
                Color = "Blue",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _controller.NewVehicle(vehicle);

            var response = result as ObjectResult;

            Assert.True(response.Value.ToString().Contains($"User with ID: {vehicle.UserId} does not exist"));
        }
        [Fact]
        public async Task NewVehicle_UseNotFound_and_InvalidLicensePlate_SubMessage2()
        {
            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "ABCD-9-2",
                Make = "Toyota",
                Model = "Corolla",
                Color = "Blue",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _controller.NewVehicle(vehicle);

            var response = result as ObjectResult;

            Assert.True(response.Value.ToString().Contains($"Not a valid License Plate format."));
        }
        [Fact]
        public async Task NewVehicle_AddVehicles_StatusCodes()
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
                Assert.Equal(201, response.StatusCode);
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
        public async Task Retrive_User_Vehicles_Type()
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

            Assert.Equal(4, _context.Vehicles.Count());

            var result = await _controller.GetByUserId(1) as ObjectResult; // Mario's car
            Assert.IsType(typeof(Vehicle[]), result.Value);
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
        public async Task Retrive_User_Vehicles_User1_UserId()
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
            Assert.Equal(1, mario_cars[0].UserId);
            Assert.Equal(1, mario_cars[1].UserId);
            Assert.Equal(1, mario_cars[2].UserId);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User1_LicensePlate()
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
            Assert.Equal("MA-RI-01", mario_cars[0].LicensePlate);
            Assert.Equal("MA-RI-03", mario_cars[1].LicensePlate);
            Assert.Equal("MA-RI-05", mario_cars[2].LicensePlate);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User1_Make()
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
            Assert.Equal("Standard Kart_1", mario_cars[0].Model);
            Assert.Equal("B-Dasher", mario_cars[1].Model);
            Assert.Equal("LightningStar", mario_cars[2].Model);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User1_Model()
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
            Assert.Equal("MKDS_BETA", mario_cars[0].Make);
            Assert.Equal("MKDS_SET1", mario_cars[1].Make);
            Assert.Equal("MKDS_SET3", mario_cars[2].Make);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User1_Color()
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
            Assert.Equal("Red", mario_cars[0].Color);
            Assert.Equal("White", mario_cars[1].Color);
            Assert.Equal("Gold", mario_cars[2].Color);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User1_Year()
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
            Assert.Equal(mario_cars[0].Year, 2002);
            Assert.Equal(mario_cars[1].Year, 2005);
            Assert.Equal(mario_cars[2].Year, 2006);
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
        public async Task Retrive_User_Vehicles_User2_UserId()
        {
            // Arrange (same setup as above)
            User Mario = new() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.AddRange(Mario, Luigi);

            Vehicle[] vehicles =
            {
                new() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (var car in vehicles)
                await _controller.NewVehicle(car);

            var result = await _controller.GetByUserId(2) as ObjectResult;
            Vehicle[] luigi_cars = result.Value as Vehicle[];

            Assert.Equal(2, luigi_cars[0].UserId);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_User2_LicensePlate()
        {
            // Arrange
            User Mario = new() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.AddRange(Mario, Luigi);

            Vehicle[] vehicles =
            {
                new() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (var car in vehicles)
                await _controller.NewVehicle(car);

            var result = await _controller.GetByUserId(2) as ObjectResult;
            Vehicle[] luigi_cars = result.Value as Vehicle[];

            Assert.Equal("LU-IG-12", luigi_cars[0].LicensePlate);
        }

        [Fact]
        public async Task Retrive_User_Vehicles_User2_Make()
        {
            // Arrange
            User Mario = new() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.AddRange(Mario, Luigi);

            Vehicle[] vehicles =
            {
                new() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (var car in vehicles)
                await _controller.NewVehicle(car);

            var result = await _controller.GetByUserId(2) as ObjectResult;
            Vehicle[] luigi_cars = result.Value as Vehicle[];

            Assert.Equal("MKDS_TEST", luigi_cars[0].Make);
        }

        [Fact]
        public async Task Retrive_User_Vehicles_User2_Model()
        {
            // Arrange
            User Mario = new() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.AddRange(Mario, Luigi);

            Vehicle[] vehicles =
            {
                new() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (var car in vehicles)
                await _controller.NewVehicle(car);

            var result = await _controller.GetByUserId(2) as ObjectResult;
            Vehicle[] luigi_cars = result.Value as Vehicle[];

            Assert.Equal("Standard Kart_2", luigi_cars[0].Model);
        }

        [Fact]
        public async Task Retrive_User_Vehicles_User2_Color()
        {
            // Arrange
            User Mario = new() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.AddRange(Mario, Luigi);

            Vehicle[] vehicles =
            {
                new() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (var car in vehicles)
                await _controller.NewVehicle(car);

            var result = await _controller.GetByUserId(2) as ObjectResult;
            Vehicle[] luigi_cars = result.Value as Vehicle[];

            Assert.Equal("Green", luigi_cars[0].Color);
        }

        [Fact]
        public async Task Retrive_User_Vehicles_User2_Year()
        {
            // Arrange
            User Mario = new() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.AddRange(Mario, Luigi);

            Vehicle[] vehicles =
            {
                new() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (var car in vehicles)
                await _controller.NewVehicle(car);

            var result = await _controller.GetByUserId(2) as ObjectResult;
            Vehicle[] luigi_cars = result.Value as Vehicle[];

            Assert.Equal(2003, luigi_cars[0].Year);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_NotFound_Vehicles_StatusCode()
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

            var result = await _controller.GetByUserId(3) as ObjectResult; // Luigi's car
            Assert.Equal(404, result.StatusCode);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_NotFound_Vehicles_Message()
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

            var result = await _controller.GetByUserId(3) as ObjectResult; // Luigi's car
            Assert.Equal("No vehicle registered", result.Value);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_NotFound_User_StatusCode()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role="User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            // User Bowser = new User() { Username = "Bowser", Email = "Nitendo@EvilMark.com", Password = "Peaches", Role="User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);
            // _context.Users.Add(Bowser);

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
            
            int id = 3;
            var result = await _controller.GetByUserId(id) as ObjectResult; // Luigi's car
            Assert.Equal(404, result.StatusCode);
        }
        [Fact]
        public async Task Retrive_User_Vehicles_NotFound_User_Message()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            // User Bowser = new User() { Username = "Bowser", Email = "Nitendo@EvilMark.com", Password = "Peaches", Role="User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);
            // _context.Users.Add(Bowser);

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

            int id = 3;
            var result = await _controller.GetByUserId(id) as ObjectResult; // Luigi's car
            Assert.Equal($"User with ID: {id} does not exist", result.Value);
        }
        [Fact]
        public async Task GetVehicleById_NotFound_StatusCode()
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

            var result = await _controller.GetByVehicleId(5) as ObjectResult; // id 5 does not exist
            Assert.Equal(404, result.StatusCode);
        }
        [Fact]
        public async Task GetVehicleById_NotFound_Message()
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
            int id = 5;
            var result = await _controller.GetByVehicleId(id) as ObjectResult; // id 5 does not exist
            Assert.Equal($"No vehicle with id {id} found", result.Value);
        }
        [Fact]
        public async Task GetVehicleById_StatusCode()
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

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.Equal(200, Mario_car.StatusCode);
            Assert.Equal(200, Luigi_car.StatusCode);
            Assert.Equal(200, Mario_alt.StatusCode);
            Assert.Equal(200, Mario_light.StatusCode);
        }
        [Fact]
        public async Task GetVehicleById_UserId()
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

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.IsType(typeof(Vehicle), Mario_car.Value);
            Vehicle Mario_1 = Mario_car.Value as Vehicle;
            Vehicle Luigi_1 = Luigi_car.Value as Vehicle;
            Vehicle Mario_2 = Mario_alt.Value as Vehicle;
            Vehicle Mario_3 = Mario_light.Value as Vehicle;
            Assert.Equal(1, Mario_1.UserId);
            Assert.Equal(2, Luigi_1.UserId);
            Assert.Equal(1, Mario_2.UserId);
            Assert.Equal(1, Mario_3.UserId);
        }
        [Fact]
        public async Task GetVehicleById_LicencePlate()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS", Model = "Standard Kart", Color = "Red", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS", Model = "Standard Kart", Color = "Green", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.IsType(typeof(Vehicle), Mario_car.Value);
            Vehicle Mario_1 = Mario_car.Value as Vehicle;
            Vehicle Luigi_1 = Luigi_car.Value as Vehicle;
            Vehicle Mario_2 = Mario_alt.Value as Vehicle;
            Vehicle Mario_3 = Mario_light.Value as Vehicle;
            Assert.Equal("MA-RI-01", Mario_1.LicensePlate);
            Assert.Equal("LU-IG-12", Luigi_1.LicensePlate);
            Assert.Equal("MA-RI-03", Mario_2.LicensePlate);
            Assert.Equal("MA-RI-05", Mario_3.LicensePlate);
        }
        [Fact]
        public async Task GetVehicleById_Make()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart", Color = "Red", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart", Color = "Green", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.IsType(typeof(Vehicle), Mario_car.Value);
            Vehicle Mario_1 = Mario_car.Value as Vehicle;
            Vehicle Luigi_1 = Luigi_car.Value as Vehicle;
            Vehicle Mario_2 = Mario_alt.Value as Vehicle;
            Vehicle Mario_3 = Mario_light.Value as Vehicle;
            Assert.Equal("MKDS_BETA", Mario_1.Make);
            Assert.Equal("MKDS_TEST", Luigi_1.Make);
            Assert.Equal("MKDS_SET1", Mario_2.Make);
            Assert.Equal("MKDS_SET3", Mario_3.Make);
        }
        [Fact]
        public async Task GetVehicleById_Model()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.IsType(typeof(Vehicle), Mario_car.Value);
            Vehicle Mario_1 = Mario_car.Value as Vehicle;
            Vehicle Luigi_1 = Luigi_car.Value as Vehicle;
            Vehicle Mario_2 = Mario_alt.Value as Vehicle;
            Vehicle Mario_3 = Mario_light.Value as Vehicle;
            Assert.Equal("Standard Kart_1", Mario_1.Model);
            Assert.Equal("Standard Kart_2", Luigi_1.Model);
            Assert.Equal("B-Dasher", Mario_2.Model);
            Assert.Equal("LightningStar", Mario_3.Model);
        }
        [Fact]
        public async Task GetVehicleById_Color()
        {
            // Arrange
            User Mario = new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] };
            User Luigi = new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] };
            _context.Users.Add(Mario);
            _context.Users.Add(Luigi);

            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            foreach (Vehicle car in vehicles)
            {
                await _controller.NewVehicle(car);
            }

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.IsType(typeof(Vehicle), Mario_car.Value);
            Vehicle Mario_1 = Mario_car.Value as Vehicle;
            Vehicle Luigi_1 = Luigi_car.Value as Vehicle;
            Vehicle Mario_2 = Mario_alt.Value as Vehicle;
            Vehicle Mario_3 = Mario_light.Value as Vehicle;
            Assert.Equal("Red", Mario_1.Color);
            Assert.Equal("Green", Luigi_1.Color);
            Assert.Equal("White", Mario_2.Color);
            Assert.Equal("Gold", Mario_3.Color);
        }
        [Fact]
        public async Task GetVehicleById_Year()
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

            Assert.Equal(4, _context.Vehicles.Count());

            var Mario_car = await _controller.GetByVehicleId(1) as ObjectResult; // Mario's car
            var Luigi_car = await _controller.GetByVehicleId(2) as ObjectResult; // Luigi's car
            var Mario_alt = await _controller.GetByVehicleId(3) as ObjectResult; // Mario's alt
            var Mario_light = await _controller.GetByVehicleId(4) as ObjectResult; // Mario's alt2

            Assert.IsType(typeof(Vehicle), Mario_car.Value);
            Vehicle Mario_1 = Mario_car.Value as Vehicle;
            Vehicle Luigi_1 = Luigi_car.Value as Vehicle;
            Vehicle Mario_2 = Mario_alt.Value as Vehicle;
            Vehicle Mario_3 = Mario_light.Value as Vehicle;
            Assert.Equal(Mario_1.Year, 2002);
            Assert.Equal(Luigi_1.Year, 2003);
            Assert.Equal(Mario_2.Year, 2005);
            Assert.Equal(Mario_3.Year, 2006);
        }
        [Fact]
        public async Task EditVehicle_StatusCode()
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

            // Act
            Vehicle newData = new Vehicle() { ID = 1, UserId = 2, LicensePlate = "LU-IG-13", Make = "Vacuum", Model = "MKDS", Color = "Red"};
            var result = await _controller.EditVehicle(newData) as ObjectResult;

            // Assert
            Assert.Equal(201, result.StatusCode);
        }
        private async Task Add_Users_and_Vehicles()
        {
            User[] users =
            {
                new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] },
                new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] },
                new User() { Username = "Bowser", Email = "Nitendo@EvilMark.com", Password = "Peaches", Role = "User", Payments = [] }
            };
           
            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            _context.Users.AddRange(users);
            _context.Vehicles.AddRange(vehicles);
        }
        [Fact]
        public async Task EditVehicle_Message()
        {
            // Arrange
            User[] users =
            {
                new User() { Username = "Mario", Email = "Nitendo@TradeMark.com", Password = "Mushroom", Role = "User", Payments = [] },
                new User() { Username = "Luigi", Email = "Nitendo@TradeMark.com", Password = "1UP", Role = "User", Payments = [] },
                new User() { Username = "Bowser", Email = "Nitendo@EvilMark.com", Password = "Peaches", Role = "User", Payments = [] }
            };
           
            Vehicle[] vehicles =
            {
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-01", Make = "MKDS_BETA", Model = "Standard Kart_1", Color = "Red", Year = 2002, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-03", Make = "MKDS_SET1", Model = "B-Dasher", Color = "White", Year = 2005, CreatedAt = DateTime.UtcNow},
                new Vehicle() { UserId = 1, LicensePlate = "MA-RI-05", Make = "MKDS_SET3", Model = "LightningStar", Color = "Gold", Year = 2006, CreatedAt = DateTime.UtcNow}
            };

            _context.Users.AddRange(users);
            _context.Vehicles.AddRange(vehicles);

            // Act
            Vehicle newData = new Vehicle() { UserId = 2, LicensePlate = "LU-IG-12", Make = "MKDS_TEST", Model = "Standard Kart_2", Color = "Green", Year = 2003, CreatedAt = DateTime.UtcNow };
            var result = await _controller.EditVehicle(newData);

            // Assert
            
        }
        [Fact]
        public async Task EditVehicle_NotFound_StatusCode()
        {
            // Arrange
            
            // Act

            // Assert
            // Assert.IsType<NotFoundObjectResult>(result);
        }
        [Fact]
        public async Task EditVehicle_NotFound_Message()
        {
            // Arrange
            
            // Act 

            // Assert
            // Assert.Equal($"No matching vehicle found to edit with ID of {id}", result.Value);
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
        public async Task DeleteVehicle_StatusCode()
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


            for (int toDelete = 1; toDelete < 5; toDelete++)
            {
                var result = await _controller.DeleteVehicle(toDelete) as ObjectResult;
                Assert.Equal(200, result.StatusCode);
            }
        }
        [Fact]
        public async Task DeleteVehicle_Message()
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
                _controller.NewVehicle(car);
            }


            for (int toDelete = 1; toDelete < 5; toDelete++)
            {
                Vehicle show = _context.Vehicles.FirstOrDefault();
                var result = await _controller.DeleteVehicle(toDelete) as ObjectResult;
                Assert.Equal($"DELETE Succes:\n{show}", result.Value);
            }
        }
        [Fact]
        public async Task DeleteVehicle_NotFound_StatusCode()
        {
            // Act
            var result = await _controller.DeleteVehicle(999) as ObjectResult;

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }
        [Fact]
        public async Task DeleteVehicle_NotFound_Message()
        {
            // Act
            var result = await _controller.DeleteVehicle(999) as ObjectResult;

            // Assert
            Assert.Equal("No matching vehicle found to delete", result.Value);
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

            // Act
            await _controller.DeleteVehicle(10);

            // Assert
            Assert.False(_context.Vehicles.Any(v => v.ID == 10));
        }
        [Fact]
        public async Task DeleteVehicle_ReturnsNoContentStatus()
        {
            var car = new Vehicle { ID = 1, UserId = 1, LicensePlate = "DEL204", Make = "Test" };
            _context.Vehicles.Add(car);
            await _context.SaveChangesAsync();

            var result = await _controller.DeleteVehicle(1);

            Assert.IsType<OkObjectResult>(result);
        }
    }
}
