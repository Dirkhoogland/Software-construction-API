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
    public class Intergrations_VehicleControllerTests
    {
        private readonly HttpClient _client;

        public Intergrations_VehicleControllerTests()
        {
            _client = new HttpClient { BaseAddress = new Uri("http://localhost:5151") };
        }
        [Fact]
        public async Task Vehicle_FullLifecycle_WorksCorrectly()
        {
            var loginPayload = new
            {
                Username = "Admin",
                Password = "password"
            };

            var loginResponse = await _client.PostAsJsonAsync("login", loginPayload);
            loginResponse.Should().Be(System.Net.HttpStatusCode.OK, because: $"Response body: {loginResponse.Content.ReadAsStringAsync()}");

            string body = await loginResponse.Content.ReadAsStringAsync();

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            var token = loginJson.GetProperty("session_token").GetString()!;
            token.Should().NotBeNullOrWhiteSpace();

            int userId = 1; // SuperMario is created as user ID 3 (alice=1, bob=2 are seeded)
            
            // If the API returns user_id in the login response, extract it:
            if (loginJson.TryGetProperty("user_id", out var userIdProp))
            {
                userId = userIdProp.GetInt32();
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
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created, because: $"Response body: {createResponse.Content.ReadAsStringAsync()}");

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
            editResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, because: $"Response body: {editResponse.Content.ReadAsStringAsync()}");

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
            deleteResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, because: $"Response body: {deleteResponse.Content.ReadAsStringAsync()}");

            //
            // 8. Confirm deletion with GET
            //
            var getAfterDeleteRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/Vehicle/ByVehicleId/{vehicleId}");
            getAfterDeleteRequest.Headers.Add("Session-Token", token);
            var getAfterDelete = await _client.SendAsync(getAfterDeleteRequest);
            getAfterDelete.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound, because: $"Response body: {getAfterDelete.Content.ReadAsStringAsync()}");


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
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created, because: $"Response body: {createResponse.Content.ReadAsStringAsync()}");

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
            createResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created,  because: $"Response body: {createResponse.Content.ReadAsStringAsync()}");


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
            getByUserResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.OK,  because: $"Response body: {getByUserResponse.Content.ReadAsStringAsync()}");

            var listJson = await getByUserResponse.Content.ReadFromJsonAsync<JsonElement>();
            // listJson.GetArrayLength().Should().Be(3);
        }
    }
}
