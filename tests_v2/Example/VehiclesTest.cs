using Xunit;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Controllers;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using FluentAssertions;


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
        public async Task NewVehicle_ShouldAddVehicle()
        {
            // Arrange
            var vehicle = new Vehicle
            {
                UserId = 1,
                LicensePlate = "ABC123",
                Make = "Toyota",
                Model = "Corolla",
                Color = "Blue",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            // Act
            var result = await _controller.NewVechicle(vehicle);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();
            okResult!.Value.Should().BeOfType<Vehicle>();

            var storedVehicle = await _context.Vehicles.FirstOrDefaultAsync();
            storedVehicle.Should().NotBeNull();
            storedVehicle!.LicensePlate.Should().Be("ABC123");
        }

        [Fact]
        public async Task GetByUserId_ShouldReturnVehicles()
        {
            // Arrange
            _context.Vehicles.Add(new Vehicle { UserId = 1, LicensePlate = "XYZ999" });
            await _context.SaveChangesAsync();

            // Act
            var result = await _controller.GetByUserId(1);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();
            var vehicles = okResult!.Value as Vehicle[];
            vehicles.Should().NotBeNull();
            vehicles!.Length.Should().Be(1);
        }

        [Fact]
        public async Task EditVehicle_ShouldUpdateExistingVehicle()
        {
            // Arrange
            var existing = new Vehicle
            {
                ID = 1,
                UserId = 2,
                LicensePlate = "OLD123",
                Make = "Honda"
            };
            _context.Vehicles.Add(existing);
            await _context.SaveChangesAsync();

            var newData = new Vehicle
            {
                LicensePlate = "NEW123",
                Make = "Tesla",
                Model = "Model 3",
                Color = "Red",
                Year = 2025,
                CreatedAt = DateTime.UtcNow
            };

            // Act
            var result = await _controller.EditVechicle(2, newData);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();

            var updated = await _context.Vehicles.FirstOrDefaultAsync(v => v.UserId == 2);
            updated!.Make.Should().Be("Tesla");
            updated.LicensePlate.Should().Be("NEW123");
        }

        [Fact]
        public async Task DeleteVehicle_ShouldRemoveFromDatabase()
        {
            // Arrange
            var vehicle = new Vehicle { ID = 5, UserId = 1, LicensePlate = "DEL001" };
            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();

            // Act
            var result = await _controller.DeleteVechicle(5);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();

            var exists = await _context.Vehicles.AnyAsync(v => v.ID == 5);
            exists.Should().BeFalse();
        }
    }
}
