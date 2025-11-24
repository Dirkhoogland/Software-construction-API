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


namespace Example
{
    public class Intergrations_VehicleControllerTests  : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;

        public Intergrations_VehicleControllerTests(CustomWebApplicationFactory factory)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _factory = factory;
            _client = factory.CreateClient();
        }
        [Fact]
        public async Task GetVehicle_ById_ReturnsOk()
        {
            //
            // 1. Register user
            //
            var registerPayload = new
            {
                Username = "SuperMario",
                Password = "Mushroom",
                Name = "Mario"
            };

            var registerResponse = await _client.PostAsJsonAsync("register", registerPayload);
            registerResponse.EnsureSuccessStatusCode();   // Should be 201

            //
            // 2. Login user
            //
            var loginPayload = new
            {
                Username = "SuperMario",
                Password = "Mushroom"
            };

            var loginResponse = await _client.PostAsJsonAsync("login", loginPayload);
            loginResponse.EnsureSuccessStatusCode();

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            var token = loginJson.GetProperty("session_token").GetString();

            Assert.False(string.IsNullOrWhiteSpace(token));

            //
            // 3. Create a vehicle using the real API endpoint
            //
            var createVehiclePayload = new
            {
                UserId = 1,
                Make = "MKDS",
                Model = "Standard Kart",
                LicensePlate = "MA-RI-01",
                Color = "Red",
                Year = 2005
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Vehicle/New/Vehicle");
            request.Headers.Add("Session-Token", token);
            request.Content = JsonContent.Create(createVehiclePayload);

            var createVehicleResponse = await _client.SendAsync(request);
            createVehicleResponse.EnsureSuccessStatusCode();

            var createdVehicleJson = await createVehicleResponse.Content.ReadFromJsonAsync<JsonElement>();
            int vehicleId = createdVehicleJson.GetProperty("id").GetInt32();

            //
            // 4. Test the endpoint: GET /api/vehicles/ByVehicleId/{id}
            //
            var getResponse = await _client.GetAsync($"/api/Vehicle/ByVehicleId/{vehicleId}");
            getResponse.EnsureSuccessStatusCode(); // ✔ Must be 200

            //
            // 5. Validate response is OK
            //
            var vehicleJson = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("MKDS", vehicleJson.GetProperty("make").GetString());

            var logoutResponse = await _client.PostAsJsonAsync("login", loginPayload);
            logoutResponse.EnsureSuccessStatusCode();   // Should be 200

            // //
            // // 6. Check new user with no veicle ddata
            // // 

            // registerPayload = new
            // {
            //     Username = "SuperLuigi",
            //     Password = "1UP",
            //     Name = "Luigi"
            // };

            // registerResponse = await _client.PostAsJsonAsync("register", registerPayload);
            // registerResponse.EnsureSuccessStatusCode();   // Should be 201

            // loginPayload = new
            // {
            //     Username = "SuperLuigi",
            //     Password = "1UP"
            // };
        }
    }
}
