using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Intergration_tests
{
    public sealed class Intergration_ParkingSessionsControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public Intergration_ParkingSessionsControllerTest(CustomWebApplicationFactory factory)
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
        public async Task ParkingSessions_Start_MissingLicensePlate_ReturnsBadRequest()
        {
            var token = await LoginAsync("alice");

            var req = new HttpRequestMessage(HttpMethod.Post, "/parking-lots/1/sessions/start");
            req.Headers.Add("Session-Token", token);
            req.Content = JsonContent.Create(new { LicensePlate = "" });

            var res = await _client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task ParkingSessions_Stop_MissingLicensePlate_ReturnsBadRequest()
        {
            var token = await LoginAsync("alice");

            var req = new HttpRequestMessage(HttpMethod.Post, "/parking-lots/1/sessions/stop");
            req.Headers.Add("Session-Token", token);
            req.Content = JsonContent.Create(new { LicensePlate = "" });

            var res = await _client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }
}
