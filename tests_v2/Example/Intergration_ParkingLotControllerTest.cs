using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Mobypark_api_v2.Models.Enums;
using Xunit;


namespace Example
{
    public class Intergration_ParkingLotControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;

        public Intergration_ParkingLotControllerTest(CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task ParkingLot_FullLifecycle_WorksCorrectly()
        {
            //
            // 1. Register admin user
            //
            var adminRegister = new
            {
                Username = "AdminUser4",
                Password = "SecurePW!",
                Name = "Boss",
                Role = (Role)2
            };

            var regResponse = await _client.PostAsJsonAsync("register", adminRegister);
            regResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            //
            // 2. Login admin user
            //
            var login = new
            {
                Username = "AdminUser4",
                Password = "SecurePW!"
            };

            var loginResponse = await _client.PostAsJsonAsync("login", login);
            loginResponse.EnsureSuccessStatusCode();

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            string token = loginJson.GetProperty("session_token").GetString()!;
            token.Should().NotBeNullOrWhiteSpace();

            //
            // 3. Create Parking Lot (POST)
            //
            var createPayload = new
            {
                Name = "Main Garage",
                Location = "Center Street",
                Capacity = 100,
                Available = 80,
                Reserved = 10,
                Tariff = 2.50m,
                DayTariff = 20.00m
            };

            var createReq = new HttpRequestMessage(HttpMethod.Post, "/parking-lots");
            createReq.Headers.Add("Session-Token", token);
            createReq.Content = JsonContent.Create(createPayload);

            var createResponse = await _client.SendAsync(createReq);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var createdJson = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
            int lotId = createdJson.GetProperty("id").GetInt32();
            lotId.Should().BeGreaterThan(0);

            //
            // 4. GET /parking-lots/{id}
            //
            var getResponse = await _client.GetAsync($"/parking-lots/{lotId}");
            getResponse.EnsureSuccessStatusCode();

            var getJson = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
            getJson.GetProperty("name").GetString().Should().Be("Main Garage");
            getJson.GetProperty("capacity").GetInt32().Should().Be(100);

            //
            // 5. Update Parking Lot (PUT)
            // Only change Capacity and Tariff → partial update behavior
            //
            var updatePayload = new
            {
                Capacity = 120,
                Tariff = 3.00m
            };

            var updateReq = new HttpRequestMessage(HttpMethod.Put, $"/parking-lots/{lotId}");
            updateReq.Headers.Add("Session-Token", token);
            updateReq.Content = JsonContent.Create(updatePayload);

            var updateResponse = await _client.SendAsync(updateReq);
            updateResponse.EnsureSuccessStatusCode();

            //
            // 6. GET again → verify update
            //
            var getAfterUpdate = await _client.GetAsync($"/parking-lots/{lotId}");
            getAfterUpdate.EnsureSuccessStatusCode();

            var updatedJson = await getAfterUpdate.Content.ReadFromJsonAsync<JsonElement>();

            updatedJson.GetProperty("capacity").GetInt32().Should().Be(120);
            updatedJson.GetProperty("tariff").GetDecimal().Should().Be(3.00m);

            // fields that were not changed should remain the same
            updatedJson.GetProperty("name").GetString().Should().Be("Main Garage");
            updatedJson.GetProperty("available").GetInt32().Should().Be(80);
            updatedJson.GetProperty("reserved").GetInt32().Should().Be(10);
        }
    }
}
