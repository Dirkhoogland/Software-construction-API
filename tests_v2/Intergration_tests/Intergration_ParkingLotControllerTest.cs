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
            var loginPayload = new
            {
                Username = "Admin",
                Password = "password"
            };

            var loginResponse = await _client.PostAsJsonAsync("login", loginPayload);
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            string body = await loginResponse.Content.ReadAsStringAsync();

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            var token = loginJson.GetProperty("session_token").GetString()!;
            token.Should().NotBeNullOrWhiteSpace();

            int userId = -1; // SuperMario is created as user ID 3 (alice=1, bob=2 are seeded)
            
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
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created, because: $"Response body: {createResponse.Content.ReadAsStringAsync()}");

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

        [Fact]
        public async Task ParkingLot_SoftDelete_And_Vehicles_And_Checkins_Endpoints_Work()
        {
            string token = "it-admin-token-2";
            int lotId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var admin = new Mobypark_api_v2.Models.User
                {
                    Username = "itadmin2",
                    Email = "itadmin2@example.local",
                    Password = "irrelevant",
                    Role = Role.Admin
                };
                db.Users.Add(admin);
                db.Sessions.Add(new Mobypark_api_v2.Models.Session
                {
                    Token = token,
                    Username = admin.Username,
                    Name = admin.Username,
                    Role = admin.Role.ToString(),
                    DateTimeExp = DateTime.UtcNow.AddHours(1)
                });
                db.SaveChanges();
            }

            var createReq = new HttpRequestMessage(HttpMethod.Post, "/parking-lots");
            createReq.Headers.Add("Session-Token", token);
            createReq.Content = JsonContent.Create(new
            {
                Name = "IT Garage",
                Location = "Center",
                Capacity = 50,
                Available = 40,
                Reserved = 5,
                Tariff = 2.00m,
                DayTariff = 12.00m
            });
            var createResp = await _client.SendAsync(createReq);
            createResp.StatusCode.Should().Be(HttpStatusCode.Created);
            var createdJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
            lotId = createdJson.GetProperty("id").GetInt32();

            // Seed sessions + vehicles
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.ParkingSessions.Add(new Mobypark_api_v2.Models.ParkingSession { ParkingLotId = lotId, LicensePlate = "AAA111", User = "alice", Started = DateTime.UtcNow.AddMinutes(-30) });
                db.ParkingSessions.Add(new Mobypark_api_v2.Models.ParkingSession { ParkingLotId = lotId, LicensePlate = "BBB222", User = "bob", Started = DateTime.UtcNow.AddMinutes(-10) });
                db.Vehicles.Add(new Mobypark_api_v2.Models.Vehicle { UserId = 1, LicensePlate = "AAA111" });
                db.Vehicles.Add(new Mobypark_api_v2.Models.Vehicle { UserId = 2, LicensePlate = "BBB222" });
                db.SaveChanges();
            }

            // Vehicles overview
            var vehReq = new HttpRequestMessage(HttpMethod.Get, $"/parking-lots/{lotId}/vehicles");
            vehReq.Headers.Add("Session-Token", token);
            var vehResp = await _client.SendAsync(vehReq);
            vehResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Check-ins with pagination
            var chkReq = new HttpRequestMessage(HttpMethod.Get, $"/parking-lots/{lotId}/checkins?page=1&pageSize=1");
            chkReq.Headers.Add("Session-Token", token);
            var chkResp = await _client.SendAsync(chkReq);
            chkResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Stop all sessions to allow soft delete
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var sessions = db.ParkingSessions.Where(ps => ps.ParkingLotId == lotId).ToList();
                foreach (var s in sessions)
                {
                    s.Stopped = DateTime.UtcNow;
                }
                db.SaveChanges();
            }

            // Soft delete
            var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/parking-lots/{lotId}");
            delReq.Headers.Add("Session-Token", token);
            var delResp = await _client.SendAsync(delReq);
            delResp.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task SoftDelete_Forbid_WhenNonAdmin()
        {
            string token = "cust-token-1";
            int lotId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var customer = new Mobypark_api_v2.Models.User
                {
                    Username = "customer1",
                    Email = "customer1@example.local",
                    Password = "irrelevant",
                    Role = Role.Customer
                };
                db.Users.Add(customer);
                db.Sessions.Add(new Mobypark_api_v2.Models.Session
                {
                    Token = token,
                    Username = customer.Username,
                    Name = customer.Username,
                    Role = customer.Role.ToString(),
                    DateTimeExp = DateTime.UtcNow.AddHours(1)
                });
                db.SaveChanges();
            }

            // Create lot as admin to have a target
            string adminToken = "admin-token-3";
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var admin = new Mobypark_api_v2.Models.User { Username = "admin3", Email = "admin3@example.local", Password = "irrelevant", Role = Role.Admin };
                db.Users.Add(admin);
                db.Sessions.Add(new Mobypark_api_v2.Models.Session { Token = adminToken, Username = admin.Username, Name = admin.Username, Role = admin.Role.ToString(), DateTimeExp = DateTime.UtcNow.AddHours(1) });
                db.SaveChanges();
            }
            var createReq = new HttpRequestMessage(HttpMethod.Post, "/parking-lots");
            createReq.Headers.Add("Session-Token", adminToken);
            createReq.Content = JsonContent.Create(new { Name = "ForbidLot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 1m, DayTariff = 0m });
            var createResp = await _client.SendAsync(createReq);
            createResp.EnsureSuccessStatusCode();
            var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
            lotId = created.GetProperty("id").GetInt32();

            var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/parking-lots/{lotId}");
            delReq.Headers.Add("Session-Token", token); // customer token
            var delResp = await _client.SendAsync(delReq);
            delResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task SoftDelete_Conflict_WhenActiveReservations()
        {
            string token = "admin-token-4";
            int lotId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var admin = new Mobypark_api_v2.Models.User { Username = "admin4", Email = "admin4@example.local", Password = "irrelevant", Role = Role.Admin };
                db.Users.Add(admin);
                db.Sessions.Add(new Mobypark_api_v2.Models.Session { Token = token, Username = admin.Username, Name = admin.Username, Role = admin.Role.ToString(), DateTimeExp = DateTime.UtcNow.AddHours(1) });
                db.SaveChanges();
            }

            var createReq = new HttpRequestMessage(HttpMethod.Post, "/parking-lots");
            createReq.Headers.Add("Session-Token", token);
            createReq.Content = JsonContent.Create(new { Name = "ConflictLot", Location = "Loc", Capacity = 10, Available = 10, Reserved = 0, Tariff = 1m, DayTariff = 0m });
            var createResp = await _client.SendAsync(createReq);
            createResp.EnsureSuccessStatusCode();
            var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
            lotId = created.GetProperty("id").GetInt32();

            // Seed active reservation
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Reservations.Add(new Mobypark_api_v2.Models.Reservation
                {
                    UserId = 1,
                    ParkingLotId = lotId,
                    StartTime = DateTimeOffset.UtcNow.AddMinutes(-5),
                    EndTime = DateTimeOffset.UtcNow.AddMinutes(30),
                    Status = Status.Confirmed
                });
                db.SaveChanges();
            }

            var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/parking-lots/{lotId}");
            delReq.Headers.Add("Session-Token", token);
            var delResp = await _client.SendAsync(delReq);
            delResp.StatusCode.Should().Be(HttpStatusCode.Conflict);
            var payload = await delResp.Content.ReadAsStringAsync();
            payload.Should().Contain("RESERVATIONS_ACTIVE");
        }
    }
}
