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
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Net;
using System.Text.Json;


namespace Intergration_tests
{
    public class Intergration_UnAutorized
    {
        private readonly HttpClient _client;
        // private readonly CustomWebApplicationFactory _factory;

        // public intergration_UnAutorized(CustomWebApplicationFactory factory)
        // {
        //     var options = new DbContextOptionsBuilder<AppDbContext>()
        //         .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
        //         .Options;

        //     _factory = factory;
        //     _client = factory.CreateClient();
        // }
        public Intergration_UnAutorized()
        {
            _client = new HttpClient { BaseAddress = new Uri("http://localhost:5151") };
        }
        [Fact]
        public async Task Profile_Put()
        {
            // Arrange
            var updateUserDataPayload = new
            {
                Username = "SuperMario",
                Password = "Mushroom",
                Name = "Mario"
            };

            // Act
            var updateResponse = await _client.PutAsJsonAsync("profile", updateUserDataPayload);

            // Assert
            updateResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task Profile_Get()
        {
            // Arrange
            
            // Act
            var response = await _client.GetAsync("profile");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task Logout_Get()
        {
            // Arrange
            
            // Act
            var response = await _client.GetAsync("logout");

            // Assert
            
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest); // consider changing this to unautorized
        }
        [Fact]
        public async Task Billing_user_ByUserName_Unauthorized()
        {
            // Arrange
            string username = "AnyUser";

            // Act
            var response = await _client.GetAsync($"api/billing/user/{username}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Billing_GetAll_Unauthorized()
        {
            // Act
            var response = await _client.GetAsync("api/billing");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task CreateParkingLot_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var dto = new CreateParkingLotDto
            {
                Name = "Lot A",
                Location = "Test Street",
                Capacity = 50,
                Available = 50,
                Reserved = 0,
                Tariff = 2.5m,
                DayTariff = 20m
            };

            // Act
            var response = await _client.PostAsJsonAsync("parking-lots", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task UpdateParkingLot_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var dto = new UpdateParkingLotDto
            {
                Name = "Updated Lot"
            };

            // Act
            var response = await _client.PutAsJsonAsync("parking-lots/1", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        
        [Fact]
        public async Task UpdateParkingLot_WithInvalidToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var dto = new UpdateParkingLotDto { Name = "Updated Lot" };
            var request = new HttpRequestMessage(HttpMethod.Put, "parking-lots/1")
            {
                Content = JsonContent.Create(dto)
            };
            request.Headers.Add("Session-Token", "invalid-token");

            // Act
            var response = await _client.SendAsync(request);

            // Assert
            string body = await response.Content.ReadAsStringAsync();
            Assert.Equal("", body);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
         [Fact]
        public async Task StartSession_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var request = new StartSessionRequest { LicensePlate = "ABC123" };
            int lotId = 1;

            // Act
            var response = await _client.PostAsJsonAsync($"parking-lots/{lotId}/sessions/start", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task StopSession_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var request = new StopSessionDto { LicensePlate = "ABC123" };
            int lotId = 1;

            // Act
            var response = await _client.PostAsJsonAsync($"parking-lots/{lotId}/sessions/stop", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task GetSessions_WithoutToken_ShouldReturnUnauthorized()
        {
            int lotId = 1;
            var response = await _client.GetAsync($"parking-lots/{lotId}/sessions");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task GetSession_WithoutToken_ShouldReturnUnauthorized()
        {
            int lotId = 1;
            int sessionId = 1;
            var response = await _client.GetAsync($"parking-lots/{lotId}/sessions/{sessionId}");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task DeleteSession_WithoutToken_ShouldReturnUnauthorized()
        {
            int lotId = 1;
            int sessionId = 1;
            var response = await _client.DeleteAsync($"parking-lots/{lotId}/sessions/{sessionId}");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task NewVehicle_WithoutToken_ShouldReturnUnauthorized()
        {
            var payload = new NewVehicleDTO
            {
                UserId = 1,
                LicensePlate = "AB-12-CD",
                Make = "TestMake",
                Model = "TestModel",
                Color = "Black",
                Year = 2025
            };

            var response = await _client.PostAsJsonAsync("api/vehicle/NEW/Vehicle", payload);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task EditVehicle_WithoutToken_ShouldReturnUnauthorized()
        {
            var payload = new VehicleEditDTO
            {
                ID = 1,
                UserId = 1,
                LicensePlate = "AB-12-CD",
                Make = "UpdatedMake",
                Model = "UpdatedModel",
                Color = "White",
                Year = 2025
            };

            var response = await _client.PutAsJsonAsync("api/vehicle/EDIT/Vehicle", payload);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task DeleteVehicle_WithoutToken_ShouldReturnUnauthorized()
        {
            int vehicleId = 1;
            var response = await _client.DeleteAsync($"api/vehicle/DELETE/Vehicle/{vehicleId}");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        [Fact]
        public async Task ViewVehicleID_WithoutToken_ShouldReturnUnauthorized()
        {
            int vehicleId = 1;
            var response = await _client.DeleteAsync($"api/vehicle/DELETE/Vehicle/{vehicleId}");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}
