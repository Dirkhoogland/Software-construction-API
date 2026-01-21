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
    public sealed class Intergration_DiscountCodesControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public Intergration_DiscountCodesControllerTest(CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        private async Task<string> LoginAsync(string username, string password)
        {
            var loginPayload = new
            {
                Username = username,
                Password = password
            };

            var loginResponse = await _client.PostAsJsonAsync("login", loginPayload);
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var loginJson = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
            var token = loginJson.GetProperty("session_token").GetString();
            token.Should().NotBeNullOrWhiteSpace();
            return token!;
        }

        private static async Task<int> CreateParkingLotAsync(HttpClient client, string token)
        {
            var createPayload = new
            {
                Name = $"Lot-{Guid.NewGuid():N}"[..12],
                Location = "Test Street",
                Capacity = 100,
                Available = 100,
                Reserved = 0,
                Tariff = 10.00m,
                DayTariff = 100.00m
            };

            var createReq = new HttpRequestMessage(HttpMethod.Post, "/parking-lots");
            createReq.Headers.Add("Session-Token", token);
            createReq.Content = JsonContent.Create(createPayload);

            var createResponse = await client.SendAsync(createReq);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var createdJson = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
            return createdJson.GetProperty("id").GetInt32();
        }

        [Fact]
        public async Task DiscountCodes_GetAll_WithoutToken_ReturnsUnauthorized()
        {
            var response = await _client.GetAsync("/api/DiscountCodes");
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task DiscountCodes_Create_Then_Validate_Works()
        {
            var adminToken = await LoginAsync("Admin", "password");
            var lotId = await CreateParkingLotAsync(_client, adminToken);

            var code = ("SAVE" + Guid.NewGuid().ToString("N")[..6]).ToUpperInvariant();

            var createDto = new
            {
                Code = code,
                Percentage = 10.0m,
                IsActive = true,
                AllowedParkingLotIds = new[] { lotId }
            };

            var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/DiscountCodes");
            createReq.Headers.Add("Session-Token", adminToken);
            createReq.Content = JsonContent.Create(createDto);

            var createResponse = await _client.SendAsync(createReq);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

            var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
            created.GetProperty("code").GetString().Should().Be(code);

            var start = DateTimeOffset.UtcNow.AddHours(1);
            var end = start.AddHours(1);

            decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

            // First: fetch the base cost using an invalid code.
            // This gives us a stable expected value without duplicating price-calculator logic in the test.
            var invalidValidateReq = new HttpRequestMessage(HttpMethod.Post, "/api/DiscountCodes/validate");
            invalidValidateReq.Headers.Add("Session-Token", adminToken);
            invalidValidateReq.Content = JsonContent.Create(new
            {
                Code = "INVALID_CODE",
                ParkingLotId = lotId,
                StartTime = start,
                EndTime = end
            });

            var invalidValidateResponse = await _client.SendAsync(invalidValidateReq);
            invalidValidateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var invalidValidateJson = await invalidValidateResponse.Content.ReadFromJsonAsync<JsonElement>();
            invalidValidateJson.GetProperty("isValid").GetBoolean().Should().BeFalse();
            var baseCost = invalidValidateJson.GetProperty("finalAmount").GetDecimal();
            baseCost.Should().BeGreaterThan(0m);

            var validateDto = new
            {
                Code = code,
                ParkingLotId = lotId,
                StartTime = start,
                EndTime = end
            };

            var validateReq = new HttpRequestMessage(HttpMethod.Post, "/api/DiscountCodes/validate");
            validateReq.Headers.Add("Session-Token", adminToken);
            validateReq.Content = JsonContent.Create(validateDto);

            var validateResponse = await _client.SendAsync(validateReq);
            validateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var validateJson = await validateResponse.Content.ReadFromJsonAsync<JsonElement>();
            validateJson.GetProperty("isValid").GetBoolean().Should().BeTrue();
            validateJson.TryGetProperty("error", out var errorProp).Should().BeTrue();
            errorProp.ValueKind.Should().Be(JsonValueKind.Null);

            var discountAmount = validateJson.GetProperty("discountAmount").GetDecimal();
            var finalAmount = validateJson.GetProperty("finalAmount").GetDecimal();

            var expectedDiscount = Round2(baseCost * 0.10m);
            discountAmount.Should().Be(expectedDiscount);
            finalAmount.Should().Be(baseCost - expectedDiscount);
        }

        [Fact]
        public async Task DiscountCodes_Validate_EndBeforeStart_ReturnsBadRequest()
        {
            var adminToken = await LoginAsync("Admin", "password");
            var lotId = await CreateParkingLotAsync(_client, adminToken);

            var start = DateTimeOffset.UtcNow.AddHours(2);
            var end = start.AddHours(-1);

            var validateReq = new HttpRequestMessage(HttpMethod.Post, "/api/DiscountCodes/validate");
            validateReq.Headers.Add("Session-Token", adminToken);
            validateReq.Content = JsonContent.Create(new
            {
                Code = "INVALID_CODE",
                ParkingLotId = lotId,
                StartTime = start,
                EndTime = end
            });

            var response = await _client.SendAsync(validateReq);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task DiscountCodes_GetAll_WithAdminToken_ReturnsOk()
        {
            var adminToken = await LoginAsync("Admin", "password");

            var request = new HttpRequestMessage(HttpMethod.Get, "/api/DiscountCodes");
            request.Headers.Add("Session-Token", adminToken);

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
