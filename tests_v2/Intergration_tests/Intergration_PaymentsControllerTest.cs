using System;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mobypark_api_v2.Data;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Xunit;

namespace Intergration_tests
{
    public sealed class Intergration_PaymentsControllerTest : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;

        public Intergration_PaymentsControllerTest(CustomWebApplicationFactory factory)
        {
            _factory = factory;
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

        private async Task<(int ParkingLotId, int ReservationId)> SeedReservationAsync(int userId, decimal cost)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var lot = new ParkingLot
            {
                Name = $"IT Lot {Guid.NewGuid():N}"[..16],
                Location = "IT Center",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = 5m,
                DayTariff = 50m
            };
            db.ParkingLots.Add(lot);
            await db.SaveChangesAsync();

            var reservation = new Reservation
            {
                UserId = userId,
                ParkingLotId = lot.ID,
                StartTime = DateTimeOffset.UtcNow.AddHours(2),
                EndTime = DateTimeOffset.UtcNow.AddHours(3),
                Status = Status.Pending,
                OriginalCost = cost,
                Cost = cost,
                DiscountAmount = 0m
            };
            db.Reservations.Add(reservation);
            await db.SaveChangesAsync();

            return (lot.ID, reservation.ID);
        }

        private async Task<(int ParkingLotId, int ParkingSessionId)> SeedStoppedParkingSessionAsync(string username, decimal tariffPerHour, decimal dayTariff)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var lot = new ParkingLot
            {
                Name = $"IT Lot {Guid.NewGuid():N}"[..16],
                Location = "IT Center",
                Capacity = 10,
                Available = 10,
                Reserved = 0,
                Tariff = tariffPerHour,
                DayTariff = dayTariff
            };
            db.ParkingLots.Add(lot);
            await db.SaveChangesAsync();

            // 61 minutes -> ceil to 2 hours
            var started = DateTime.UtcNow.AddMinutes(-61);
            var stopped = DateTime.UtcNow;
            var session = new ParkingSession
            {
                ParkingLotId = lot.ID,
                LicensePlate = "IT-TEST-123",
                User = username,
                Started = started,
                Stopped = stopped
            };
            db.ParkingSessions.Add(session);
            await db.SaveChangesAsync();

            return (lot.ID, session.Id);
        }

        [Fact]
        public async Task PostPayment_MissingTransaction_ReturnsBadRequest()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;
            var (_, reservationId) = await SeedReservationAsync(userId, cost: 5m);

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            request.Headers.Add("Session-Token", token);
            request.Content = JsonContent.Create(new
            {
                Transaction = "",
                Amount = 5m,
                InitiatorId = userId,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task PostPayment_InvalidInitiatorId_ReturnsBadRequest()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;
            var (_, reservationId) = await SeedReservationAsync(userId, cost: 5m);

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            request.Headers.Add("Session-Token", token);
            request.Content = JsonContent.Create(new
            {
                Transaction = "it-tx-" + Guid.NewGuid().ToString("N")[..8],
                Amount = 5m,
                InitiatorId = 0,
                ReservationId = reservationId,
                Completed = true
            });

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetRefund_EmptyTransaction_ReturnsBadRequest()
        {
            var token = await LoginAsync("Admin", "password");
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/Payments/Refund/%20");
            request.Headers.Add("Session-Token", token);

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task PostPayment_ReturnsPaymentPostDto_AndOmitsCreatedAt()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2; // seeded in AppDbContext
            var (_, reservationId) = await SeedReservationAsync(userId, cost: 5m);

            var tx = "it-tx-" + Guid.NewGuid().ToString("N")[..8];

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            request.Headers.Add("Session-Token", token);
            request.Content = JsonContent.Create(new
            {
                Transaction = tx,
                Amount = 5m,
                InitiatorId = userId,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var bodyText = await response.Content.ReadAsStringAsync();
            var bodyJson = JsonSerializer.Deserialize<JsonElement>(bodyText);
            bodyJson.TryGetProperty("createdAt", out _).Should().BeFalse();

            var dto = JsonSerializer.Deserialize<PaymentPostDto>(bodyText, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            dto.Should().NotBeNull();
            dto!.Transaction.Should().Be(tx);
            dto.Amount.Should().Be(5m);
            dto.InitiatorId.Should().Be(userId);
            dto.ReservationId.Should().Be(reservationId);
            dto.Completed.Should().BeTrue();
            dto.Hash.Should().Be("it-hash");
            dto.Id.Should().BeGreaterThan(0);

            // Side effect: BillingInformation is created when Completed=true.
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var billing = await db.BillingInformations.AsNoTracking().FirstOrDefaultAsync(b => b.PaymentId == dto.Id);
            billing.Should().NotBeNull();
            billing!.Amount.Should().Be(5m);
        }

        [Fact]
        public async Task PostPayment_AmountMismatch_ReturnsUnprocessableEntity()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;
            var (_, reservationId) = await SeedReservationAsync(userId, cost: 5m);

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            request.Headers.Add("Session-Token", token);
            request.Content = JsonContent.Create(new
            {
                Transaction = "it-tx-" + Guid.NewGuid().ToString("N")[..8],
                Amount = 4m, // does not match reservation.Cost
                InitiatorId = userId,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        }

        [Fact]
        public async Task PostPayment_DuplicateTransaction_ReturnsConflict()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;
            var (_, reservationId) = await SeedReservationAsync(userId, cost: 5m);

            var tx = "it-tx-dup-" + Guid.NewGuid().ToString("N")[..6];

            HttpRequestMessage NewReq()
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
                req.Headers.Add("Session-Token", token);
                req.Content = JsonContent.Create(new
                {
                    Transaction = tx,
                    Amount = 5m,
                    InitiatorId = userId,
                    ReservationId = reservationId,
                    Completed = true,
                    Hash = "it-hash"
                });
                return req;
            }

            var first = await _client.SendAsync(NewReq());
            first.StatusCode.Should().Be(HttpStatusCode.OK);

            var second = await _client.SendAsync(NewReq());
            second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task GetPayment_ById_ReturnsOkAndIncludesCreatedAt()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;
            var (_, reservationId) = await SeedReservationAsync(userId, cost: 5m);

            var tx = "it-tx-" + Guid.NewGuid().ToString("N")[..8];

            var postReq = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            postReq.Headers.Add("Session-Token", token);
            postReq.Content = JsonContent.Create(new
            {
                Transaction = tx,
                Amount = 5m,
                InitiatorId = userId,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });

            var postResp = await _client.SendAsync(postReq);
            postResp.StatusCode.Should().Be(HttpStatusCode.OK);

            var postDto = await postResp.Content.ReadFromJsonAsync<PaymentPostDto>();
            postDto.Should().NotBeNull();
            postDto!.Id.Should().BeGreaterThan(0);

            var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/Payments/{postDto.Id}");
            getReq.Headers.Add("Session-Token", token);
            var getResp = await _client.SendAsync(getReq);
            getResp.StatusCode.Should().Be(HttpStatusCode.OK);

            var json = await getResp.Content.ReadFromJsonAsync<JsonElement>();
            json.TryGetProperty("createdAt", out var createdAtProp).Should().BeTrue();
            createdAtProp.GetString().Should().NotBeNullOrWhiteSpace();
            json.GetProperty("initiatorUsername").GetString().Should().Be("alice");
        }

        [Fact]
        public async Task GetByInitiatorId_NonAdmin_OtherUser_ReturnsForbidden()
        {
            var token = await LoginAsync("alice", "password");
            var otherUserId = 3; // bob

            var request = new HttpRequestMessage(HttpMethod.Get, $"/api/Payments/initiator/{otherUserId}");
            request.Headers.Add("Session-Token", token);

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task GetByInitiatorId_Admin_CanAccessOtherUsersPayments()
        {
            // Arrange: create a payment for alice
            var aliceToken = await LoginAsync("alice", "password");
            var aliceId = 2;
            var (_, reservationId) = await SeedReservationAsync(aliceId, cost: 5m);

            var tx = "it-tx-" + Guid.NewGuid().ToString("N")[..8];
            var postReq = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            postReq.Headers.Add("Session-Token", aliceToken);
            postReq.Content = JsonContent.Create(new
            {
                Transaction = tx,
                Amount = 5m,
                InitiatorId = aliceId,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });
            var postResp = await _client.SendAsync(postReq);
            postResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Act: admin reads alice's payments
            var adminToken = await LoginAsync("Admin", "password");
            var getReq = new HttpRequestMessage(HttpMethod.Get, $"/api/Payments/initiator/{aliceId}");
            getReq.Headers.Add("Session-Token", adminToken);
            var getResp = await _client.SendAsync(getReq);

            // Assert
            getResp.StatusCode.Should().Be(HttpStatusCode.OK);
            var listJson = await getResp.Content.ReadFromJsonAsync<JsonElement>();
            listJson.ValueKind.Should().Be(JsonValueKind.Array);
            listJson.GetArrayLength().Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task PostPayment_Completed_ConfirmsReservedDiscountUsage()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;

            int reservationId;
            string discountCode;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var lot = new ParkingLot
                {
                    Name = $"IT Lot {Guid.NewGuid():N}"[..16],
                    Location = "IT Center",
                    Capacity = 10,
                    Available = 10,
                    Reserved = 0,
                    Tariff = 5m,
                    DayTariff = 50m
                };
                db.ParkingLots.Add(lot);
                await db.SaveChangesAsync();

                var reservation = new Reservation
                {
                    UserId = userId,
                    ParkingLotId = lot.ID,
                    StartTime = DateTimeOffset.UtcNow.AddHours(2),
                    EndTime = DateTimeOffset.UtcNow.AddHours(3),
                    Status = Status.Pending,
                    OriginalCost = 5m,
                    Cost = 4.50m,
                    DiscountAmount = 0.50m
                };
                db.Reservations.Add(reservation);

                var dc = new DiscountCode
                {
                    Code = ("SAVE" + Guid.NewGuid().ToString("N")[..6]).ToUpperInvariant(),
                    Type = DiscountType.FixedAmount,
                    Value = 0.50m,
                    ValidFrom = DateTimeOffset.UtcNow.AddDays(-1),
                    IsActive = true
                };
                db.DiscountCodes.Add(dc);
                await db.SaveChangesAsync();

                // reserved usage awaiting confirmation
                db.DiscountUsages.Add(new DiscountUsage
                {
                    DiscountCodeId = dc.Id,
                    UserId = userId,
                    ReservationId = reservation.ID,
                    OriginalAmount = 5m,
                    DiscountAmount = 0.50m,
                    FinalAmount = 4.50m,
                    Status = DiscountUsageStatus.Reserved
                });
                await db.SaveChangesAsync();

                reservationId = reservation.ID;
                discountCode = dc.Code;
            }

            var req = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            req.Headers.Add("Session-Token", token);
            req.Content = JsonContent.Create(new
            {
                Transaction = "it-tx-" + Guid.NewGuid().ToString("N")[..8],
                Amount = 4.50m, // must match reservation.Cost
                InitiatorId = userId,
                ReservationId = reservationId,
                Completed = true,
                Hash = "it-hash"
            });

            var resp = await _client.SendAsync(req);
            resp.StatusCode.Should().Be(HttpStatusCode.OK);

            using var scope2 = _factory.Services.CreateScope();
            var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
            var usage = await db2.DiscountUsages.AsNoTracking().SingleAsync(u => u.ReservationId == reservationId);
            usage.Status.Should().Be(DiscountUsageStatus.Confirmed);
            usage.ConfirmedAt.Should().NotBeNull();
            usage.DiscountCodeId.Should().BeGreaterThan(0);
            discountCode.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public async Task PostPayment_ForStoppedParkingSession_ComputesAmountServerSide()
        {
            var token = await LoginAsync("alice", "password");
            var userId = 2;

            var (_, parkingSessionId) = await SeedStoppedParkingSessionAsync("alice", tariffPerHour: 5m, dayTariff: 50m);
            var tx = "it-tx-session-" + Guid.NewGuid().ToString("N")[..8];

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
            request.Headers.Add("Session-Token", token);
            request.Content = JsonContent.Create(new
            {
                Transaction = tx,
                // Amount omitted -> server computes
                InitiatorId = userId,
                ParkingSessionId = parkingSessionId,
                Completed = true,
                Hash = "it-hash"
            });

            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var dto = await response.Content.ReadFromJsonAsync<PaymentPostDto>(new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            dto.Should().NotBeNull();
            dto!.Transaction.Should().Be(tx);
            dto.ParkingSessionId.Should().Be(parkingSessionId);
            dto.ReservationId.Should().BeNull();
            dto.Amount.Should().Be(10m); // 2 hours * 5m

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var billing = await db.BillingInformations.AsNoTracking().FirstOrDefaultAsync(b => b.PaymentId == dto.Id);
            billing.Should().NotBeNull();
            billing!.Amount.Should().Be(10m);
        }
    }
}
