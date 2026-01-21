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
    public class Intergrations_VehicleControllerTests : IClassFixture<CustomWebApplicationFactory>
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

        private async Task<string> LoginAsync(string username, string password = "password")
        {
            var loginResponse = await _client.PostAsJsonAsync("login", new { Username = username, Password = password });
            loginResponse.EnsureSuccessStatusCode();
            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            return loginJson.GetProperty("session_token").GetString()!;
        }
        [Fact]
        public async Task Vehicle_FullLifecycle_WorksCorrectly()
        {
            //
            // 1. Register user
            //
            // var registerPayload = new
            // {
            //     // expected id 3 (two seeded users exist: alice=1, bob=2)
            //     Username = "SuperMario",
            //     Password = "Mushroom",
            //     Name = "Mario"
            // };

            // var registerResponse = await _client.PostAsJsonAsync("register", registerPayload);
            // registerResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

            //
            // 2. Login user
            //
            var loginPayload = new
            {
                Username = "Admin",
                Password = "password"
            };

            var loginResponse = await _client.PostAsJsonAsync("login", loginPayload);
            loginResponse.EnsureSuccessStatusCode();

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            string token = loginJson.GetProperty("session_token").GetString()!;
            token.Should().NotBeNullOrWhiteSpace();

            // Resolve the actual user ID for SuperMario from the test database
            int userId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var user = await db.Users.FirstOrDefaultAsync(u => u.Username == "SuperMario");
                user.Should().NotBeNull();
                userId = user!.ID;
            }

            //
            // 3. Create a vehicle (POST)
            //
            var createVehiclePayload = new
            {
                UserId = userId,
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
            var getByIdRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/Vehicle/ByVehicleId/{vehicleId}");
            getByIdRequest.Headers.Add("Session-Token", token);
            var getByIdResponse = await _client.SendAsync(getByIdRequest);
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
                UserId = userId,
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
            var getAfterEditRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/Vehicle/ByVehicleId/{vehicleId}");
            getAfterEditRequest.Headers.Add("Session-Token", token);
            var getAfterEdit = await _client.SendAsync(getAfterEditRequest);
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
            var getAfterDeleteRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/Vehicle/ByVehicleId/{vehicleId}");
            getAfterDeleteRequest.Headers.Add("Session-Token", token);
            var getAfterDelete = await _client.SendAsync(getAfterDeleteRequest);
            getAfterDelete.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);


            //
            // 9. Craete 3 vehicles for get by user_id test
            //
            createVehiclePayload = new
            {
                UserId = userId,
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
                UserId = userId,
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
                UserId = userId,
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


            var getByUserRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/Vehicle/ByUserId/{userId}");
            getByUserRequest.Headers.Add("Session-Token", token);
            var getByUserResponse = await _client.SendAsync(getByUserRequest);
            getByUserResponse.EnsureSuccessStatusCode();

            var listJson = await getByUserResponse.Content.ReadFromJsonAsync<JsonElement>();
            listJson.GetArrayLength().Should().Be(3);
        }

        [Fact]
        public async Task Vehicle_NewVehicle_InvalidPayload_ReturnsBadRequest()
        {
            var token = await LoginAsync("Admin");

            var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/Vehicle/NEW/Vehicle");
            createRequest.Headers.Add("Session-Token", token);
            createRequest.Content = JsonContent.Create(new
            {
                UserId = 0,
                LicensePlate = "",
                Make = "X",
                Model = "Y"
            });

            var resp = await _client.SendAsync(createRequest);
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Vehicle_Edit_NonExisting_ReturnsNotFound_Not500()
        {
            var token = await LoginAsync("Admin");
            var editRequest = new HttpRequestMessage(HttpMethod.Put, "/api/Vehicle/EDIT/Vehicle");
            editRequest.Headers.Add("Session-Token", token);
            editRequest.Content = JsonContent.Create(new
            {
                ID = 999999,
                UserId = 4,
                Make = "MKDS",
                Model = "B-Dasher",
                LicensePlate = "MA-RI-02",
                Color = "White",
                Year = 2005
            });

            var resp = await _client.SendAsync(editRequest);
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Vehicle_Delete_NonExisting_ReturnsNotFound_Not500()
        {
            var token = await LoginAsync("Admin");

            var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/Vehicle/DELETE/Vehicle/999999");
            deleteRequest.Headers.Add("Session-Token", token);

            var resp = await _client.SendAsync(deleteRequest);
            resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}
