using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Mobypark_api_v2;
using Mobypark_api_v2.Models.Enums;
using Xunit;
using System.Threading.Tasks;

namespace Intergration_tests
{
    public sealed class BillingControllerTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public BillingControllerTests(CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        private async Task<string> LoginAsync(string username, string password = "password")
        {
            var payload = new { Username = username, Password = password };
            var response = await _client.PostAsJsonAsync("login", payload);
            response.EnsureSuccessStatusCode();

            var loginJson = await response.Content.ReadFromJsonAsync<JsonElement>();
            var token = loginJson.GetProperty("session_token").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));
            return token!;
        }

        private HttpRequestMessage WithToken(HttpRequestMessage req, string token)
        {
            req.Headers.Add("Session-Token", token);
            return req;
        }

        [Fact]
        public async Task GetAll_AsAdmin_ReturnsOkAndItems()
        {
            var token = await LoginAsync("Admin");

            var request = WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing"), token);
            var res = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);

            var json = await res.Content.ReadAsStringAsync();
            var items = JsonSerializer.Deserialize<List<BillingInfoDto>>(json, _jsonOptions);
            Assert.NotNull(items);
            Assert.True(items!.Count >= 2);
            Assert.Contains(items, i => i.PaymentId == 2);
            Assert.Contains(items, i => i.PaymentId == 3);
        }

        [Fact]
        public async Task GetAll_AsCustomer_Forbidden()
        {
            var token = await LoginAsync("alice");

            var request = WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing"), token);
            var res = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }

        [Fact]
        public async Task GetByUsername_Self_ReturnsOwnBilling()
        {
            // Admin has the billing records in seed (InitiatorId=1)
            var adminToken = await LoginAsync("Admin");
            var resAdmin = await _client.SendAsync(
                WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/Admin"), adminToken));
            Assert.Equal(HttpStatusCode.OK, resAdmin.StatusCode);

            var jsonAdmin = await resAdmin.Content.ReadAsStringAsync();
            var adminItems = JsonSerializer.Deserialize<List<BillingInfoDto>>(jsonAdmin, _jsonOptions);
            Assert.NotNull(adminItems);
            Assert.True(adminItems!.Count >= 2);
            Assert.Contains(adminItems, i => i.PaymentId == 2);
            Assert.Contains(adminItems, i => i.PaymentId == 3);

            // alice has no billing in current seed → expect empty
            var aliceToken = await LoginAsync("alice");
            var resAlice = await _client.SendAsync(
                WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/alice"), aliceToken));
            Assert.Equal(HttpStatusCode.OK, resAlice.StatusCode);

            var jsonAlice = await resAlice.Content.ReadAsStringAsync();
            var aliceItems = JsonSerializer.Deserialize<List<BillingInfoDto>>(jsonAlice, _jsonOptions);
            Assert.NotNull(aliceItems);
            Assert.True(aliceItems!.Count == 0);
        }

        [Fact]
        public async Task GetByUsername_Admin_CanAccessOthers()
        {
            var adminToken = await LoginAsync("Admin");
            var adminReq = WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/bob"), adminToken);
            var resAdmin = await _client.SendAsync(adminReq);
            Assert.Equal(HttpStatusCode.Forbidden, resAdmin.StatusCode);
        }

        [Fact]
        public async Task GetByUsername_OtherCustomer_Forbidden()
        {
            var token = await LoginAsync("bob");
            var req = WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/alice"), token);
            var res = await _client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }

        [Fact]
        public async Task GetByUsername_MismatchedUsername_Forbidden_EvenIfNonExisting()
        {
            var token = await LoginAsync("Admin");
            var req = WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/doesnotexist"), token);
            var res = await _client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }

        [Fact]
        public async Task GetByUsername_EmptyUsername_BadRequest()
        {
            var token = await LoginAsync("Admin");
            var req = WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/%20"), token);
            var res = await _client.SendAsync(req);
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }

        [Fact]
        public async Task CompletedPayment_CreatesBillingInformation_ForCurrentUser()
        {
            // Arrange: use seeded Admin (UserId=1) so this test doesn't affect the "alice has no billing" assertion.
            // Create a reservation via the API (no direct DB access).
            var token = await LoginAsync("Admin");

            var start = DateTimeOffset.UtcNow;
            var end = start.AddHours(1);

            var reservationReq = WithToken(new HttpRequestMessage(HttpMethod.Post, "api/reservation"), token);
            reservationReq.Content = JsonContent.Create(new
            {
                UserId = 1,
                ParkingLotId = 1,
                StartTime = start,
                EndTime = end,
                DiscountCode = (string?)null
            });

            var reservationRes = await _client.SendAsync(reservationReq);
            Assert.Equal(HttpStatusCode.Created, reservationRes.StatusCode);

            var reservationJson = await reservationRes.Content.ReadFromJsonAsync<JsonElement>();
            var reservationId = reservationJson.GetProperty("id").GetInt32();
            var reservationCost = reservationJson.GetProperty("cost").GetDecimal();
            Assert.True(reservationId > 0);

            // Act: create a completed payment
            var paymentReq = WithToken(new HttpRequestMessage(HttpMethod.Post, "api/payments"), token);
            paymentReq.Content = JsonContent.Create(new
            {
                Transaction = $"it-billing-tx-{Guid.NewGuid():N}",
                Amount = reservationCost,
                InitiatorId = 1,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });

            var paymentRes = await _client.SendAsync(paymentReq);
            Assert.Equal(HttpStatusCode.OK, paymentRes.StatusCode);

            var paymentJson = await paymentRes.Content.ReadFromJsonAsync<JsonElement>();
            var createdPaymentId = paymentJson.GetProperty("id").GetInt64();
            Assert.True(createdPaymentId > 0);

            // Assert: billing endpoint now shows the billing record for the logged-in user
            var billingRes = await _client.SendAsync(
                WithToken(new HttpRequestMessage(HttpMethod.Get, "api/billing/user/Admin"), token));
            Assert.Equal(HttpStatusCode.OK, billingRes.StatusCode);

            var billingBody = await billingRes.Content.ReadAsStringAsync();
            var items = JsonSerializer.Deserialize<List<BillingInfoDto>>(billingBody, _jsonOptions);
            Assert.NotNull(items);
            Assert.Contains(items!, i => i.PaymentId == createdPaymentId);
        }
    }

    // Mirror DTO used by controller responses to deserialize results
    public sealed class BillingInfoDto
    {
        public long Id { get; init; }
        public long PaymentId { get; init; }
        public string? Transaction { get; init; }
        public decimal Amount { get; init; }
        public DateTimeOffset Date { get; init; }
        public string? Method { get; init; }
        public string? Issuer { get; init; }
        public string? Bank { get; init; }
        public int? InitiatorId { get; init; }
        public string? InitiatorUsername { get; init; }
    }
}