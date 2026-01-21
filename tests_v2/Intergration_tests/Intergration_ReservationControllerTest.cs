using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Intergration_tests
{
    public sealed class Intergration_ReservationControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public Intergration_ReservationControllerTest(CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        private async Task<string> LoginAsync(string username, string password = "password")
        {
            var response = await _client.PostAsJsonAsync("login", new { Username = username, Password = password });
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            var token = json.GetProperty("session_token").GetString();
            token.Should().NotBeNullOrWhiteSpace();
            return token!;
        }

        [Fact]
        public async Task Reservation_Create_EndBeforeStart_ReturnsBadRequest()
        {
            var token = await LoginAsync("Admin");

            var start = DateTimeOffset.UtcNow.AddHours(2);
            var end = start.AddHours(-1);

            var req = new HttpRequestMessage(HttpMethod.Post, "/api/Reservation");
            req.Headers.Add("Session-Token", token);
            req.Content = JsonContent.Create(new
            {
                UserId = 1,
                ParkingLotId = 1,
                StartTime = start,
                EndTime = end,
                DiscountCode = (string?)null
            });

            var res = await _client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Reservation_Create_InvalidIds_ReturnsBadRequest()
        {
            var token = await LoginAsync("Admin");

            var start = DateTimeOffset.UtcNow.AddHours(2);
            var end = start.AddHours(1);

            var req = new HttpRequestMessage(HttpMethod.Post, "/api/Reservation");
            req.Headers.Add("Session-Token", token);
            req.Content = JsonContent.Create(new
            {
                UserId = 0,
                ParkingLotId = 0,
                StartTime = start,
                EndTime = end
            });

            var res = await _client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }
}
