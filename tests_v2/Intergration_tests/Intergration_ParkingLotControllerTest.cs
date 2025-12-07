using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models.Enums;
using Xunit;


namespace Intergration_tests
{
    public class Intergration_ParkingLotControllerTest
    {
        private readonly HttpClient _client;
        // private readonly CustomWebApplicationFactory _factory;

        // public Intergration_ParkingLotControllerTest(CustomWebApplicationFactory factory)
        // {
        //     _factory = factory;
        //     _client = factory.CreateClient();
        // }
        public Intergration_ParkingLotControllerTest()
        {
            _client = new HttpClient { BaseAddress = new Uri("http://localhost:5151") };
        }
        [Fact]
        public async Task ParkingLot_FullLifecycle_WorksCorrectly()
        {
            // Seed an Admin user and a valid session token directly in the test DB
            // string token = "it-admin-token";
            // using (var scope = _factory.Services.CreateScope())
            // {
            //     var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            //     var admin = new Mobypark_api_v2.Models.User
            //     {
            //         Username = "itadmin",
            //         Email = "itadmin@example.local",
            //         Password = "irrelevant",
            //         Role = Role.Admin
            //     };
            //     db.Users.Add(admin);
            //     db.Sessions.Add(new Mobypark_api_v2.Models.Session
            //     {
            //         Token = token,
            //         Username = admin.Username,
            //         Name = admin.Username,
            //         Role = admin.Role.ToString(),
            //         DateTimeExp = DateTime.UtcNow.AddHours(1)
            //     });
            //     db.SaveChanges();
            // }
            //
            // 1. Register user
            //
            // var registerPayload = new
            // {
            //     // expected id 3 (two seeded users exist: alice=1, bob=2)
            //     Username = "Admin",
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
            var token = loginJson.GetProperty("session_token").GetString()!;
            token.Should().NotBeNullOrWhiteSpace();

            int userId = 3; // SuperMario is created as user ID 3 (alice=1, bob=2 are seeded)
            
            // If the API returns user_id in the login response, extract it:
            if (loginJson.TryGetProperty("user_id", out var userIdProp))
            {
                userId = userIdProp.GetInt32();
            }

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
            var getReq = new HttpRequestMessage(HttpMethod.Get, $"/parking-lots/{lotId}");
            getReq.Headers.Add("Session-Token", token);
            var getResponse = await _client.SendAsync(getReq);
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
            var getAfterUpdateReq = new HttpRequestMessage(HttpMethod.Get, $"/parking-lots/{lotId}");
            getAfterUpdateReq.Headers.Add("Session-Token", token);
            var getAfterUpdate = await _client.SendAsync(getAfterUpdateReq);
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
