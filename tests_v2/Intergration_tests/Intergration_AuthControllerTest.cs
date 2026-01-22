using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Intergration_tests
{
    public sealed class Intergration_AuthControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public Intergration_AuthControllerTest(CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Register_MissingFields_ReturnsBadRequest()
        {
            var resp = await _client.PostAsJsonAsync("register", new { Username = "newuser", Email = "newuser@example.com" });
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Register_UsernameTooShort_ReturnsBadRequest()
        {
            var resp = await _client.PostAsJsonAsync("register", new { Username = "ab", Email = "ab@example.com", Password = "123456", Name = "Test" });
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Login_MissingPassword_ReturnsBadRequest()
        {
            var resp = await _client.PostAsJsonAsync("login", new { Username = "alice" });
            resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }
}
