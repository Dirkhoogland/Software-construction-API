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
        public async Task Vehicle_FullLifecycle_WorksCorrectly()
        {
            //
            // 1. Register user
            //
            var registerPayload = new
            {
                // id 4, (seeder already made 3 users)
                Username = "SuperMario",
                Password = "Mushroom",
                Name = "Mario"
            };

            var registerResponse = await _client.PostAsJsonAsync("register", registerPayload);
            registerResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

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
            string token = loginJson.GetProperty("session_token").GetString()!;
            token.Should().NotBeNullOrWhiteSpace();

            //
            // 3. Create a vehicle (POST)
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

            var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/Vehicle/NEW/Vehicle");
            createRequest.Headers.Add("Session-Token", token);
            createRequest.Content = JsonContent.Create(createVehiclePayload);

            var createResponse = await _client.SendAsync(createRequest);
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

            var createdVehicleJson = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
            int vehicleId = createdVehicleJson.GetProperty("id").GetInt32();
            vehicleId.Should().BeGreaterThan(0);

            //
            // 4. GET ByVehicleId
            //
            var getByIdResponse = await _client.GetAsync($"/api/Vehicle/ByVehicleId/{vehicleId}");
            getByIdResponse.EnsureSuccessStatusCode();

            var vehicleData = await getByIdResponse.Content.ReadFromJsonAsync<JsonElement>();
            vehicleData.GetProperty("make").GetString().Should().Be("MKDS");
            vehicleData.GetProperty("model").GetString().Should().Be("Standard Kart");

            //
            // 5. PUT Edit Vehicle
            //
            var editPayload = new
            {
                ID = vehicleId,
                UserId = 1,
                Make = "MKDS",
                Model = "B-Dasher",
                LicensePlate = "MA-RI-02",
                Color = "White",
                Year = 2005
            };

            var editRequest = new HttpRequestMessage(HttpMethod.Put, "/api/Vehicle/EDIT/Vehicle");
            editRequest.Headers.Add("Session-Token", token);
            editRequest.Content = JsonContent.Create(editPayload);

            var editResponse = await _client.SendAsync(editRequest);
            editResponse.EnsureSuccessStatusCode();

            //
            // 6. GET again → verify edit applied
            //
            var getAfterEdit = await _client.GetAsync($"/api/Vehicle/ByVehicleId/{vehicleId}");
            getAfterEdit.EnsureSuccessStatusCode();

            var editedJson = await getAfterEdit.Content.ReadFromJsonAsync<JsonElement>();
            editedJson.GetProperty("model").GetString().Should().Be("B-Dasher");
            editedJson.GetProperty("licensePlate").GetString().Should().Be("MA-RI-02");

            //
            // 7. DELETE Vehicle
            //
            var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/Vehicle/DELETE/Vehicle/{vehicleId}");
            deleteRequest.Headers.Add("Session-Token", token);

            var deleteResponse = await _client.SendAsync(deleteRequest);
            deleteResponse.EnsureSuccessStatusCode();

            //
            // 8. Confirm deletion with GET
            //
            var getAfterDelete = await _client.GetAsync($"/api/Vehicle/ByVehicleId/{vehicleId}");
            getAfterDelete.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);

            
            //
            // 9. Craete 3 vehicles for get by user_id test
            //
            createVehiclePayload = new
            {
                UserId = 3,
                Make = "MKDS",
                Model = "B-Dasher",
                LicensePlate = "MA-RI-01",
                Color = "White",
                Year = 2005
            };

            createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/Vehicle/NEW/Vehicle");
            createRequest.Headers.Add("Session-Token", token);
            createRequest.Content = JsonContent.Create(createVehiclePayload);

            createResponse = await _client.SendAsync(createRequest);
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

            createVehiclePayload = new
            {
                UserId = 3,
                Make = "MKDS",
                Model = "Standard Kart",
                LicensePlate = "MA-RI-02",
                Color = "Red",
                Year = 2005
            };


            createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/Vehicle/NEW/Vehicle");
            createRequest.Headers.Add("Session-Token", token);
            createRequest.Content = JsonContent.Create(createVehiclePayload);

            createResponse = await _client.SendAsync(createRequest);
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);


            createVehiclePayload = new
            {
                UserId = 3,
                Make = "MKDS",
                Model = "ShootingStar",
                LicensePlate = "MA-RI-03",
                Color = "Gold",
                Year = 2005
            };

            createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/Vehicle/NEW/Vehicle");
            createRequest.Headers.Add("Session-Token", token);
            createRequest.Content = JsonContent.Create(createVehiclePayload);

            createResponse = await _client.SendAsync(createRequest);
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);


            var getByUserResponse = await _client.GetAsync($"/api/Vehicle/ByUserId/3");
            getByUserResponse.EnsureSuccessStatusCode();

            var listJson = await getByUserResponse.Content.ReadFromJsonAsync<JsonElement>();
            listJson.GetArrayLength().Should().Be(3);
        }
    }
}
