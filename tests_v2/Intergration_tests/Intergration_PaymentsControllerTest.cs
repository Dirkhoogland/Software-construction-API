// using System;
// using System.Net;
// using System.Net.Http.Json;
// using System.Text.Json;
// using FluentAssertions;
// using Microsoft.Extensions.DependencyInjection;
// using Mobypark_api_v2.Data;
// using Mobypark_api_v2.Models;
// using Mobypark_api_v2.Models.Enums;
// using Xunit;

// namespace Intergration_tests
// {
//     public class Intergration_PaymentsControllerTest : IClassFixture<CustomWebApplicationFactory>
//     {
//         private readonly HttpClient _client;
//         private readonly CustomWebApplicationFactory _factory;

//         public Intergration_PaymentsControllerTest(CustomWebApplicationFactory factory)
//         {
//             _factory = factory;
//             _client = factory.CreateClient();
//         }

//         [Fact]
//         public async Task PostPayment_ReturnsPaymentPostDto_AndOmitsCreatedAt()
//         {
//             // Arrange: seed user + session + reservation
//             string token = "it-payments-token-1";
//             int userId;
//             int reservationId;

//             using (var scope = _factory.Services.CreateScope())
//             {
//                 var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

//                 var user = new User
//                 {
//                     Username = "it_customer",
//                     Email = "it_customer@example.local",
//                     Password = "irrelevant",
//                     Role = Role.Customer
//                 };
//                 db.Users.Add(user);
//                 db.SaveChanges();
//                 userId = user.ID;

//                 db.Sessions.Add(new Session
//                 {
//                     Token = token,
//                     Username = user.Username,
//                     Name = user.Username,
//                     Role = user.Role.ToString(),
//                     DateTimeExp = DateTime.UtcNow.AddHours(1)
//                 });

//                 var lot = new ParkingLot
//                 {
//                     Name = "IT Lot",
//                     Location = "Center",
//                     Capacity = 10,
//                     Available = 10,
//                     Reserved = 0,
//                     Tariff = 5m,
//                     DayTariff = 50m
//                 };
//                 db.ParkingLots.Add(lot);
//                 db.SaveChanges();

//                 var reservation = new Reservation
//                 {
//                     UserId = userId,
//                     ParkingLotId = lot.ID,
//                     StartTime = DateTimeOffset.UtcNow,
//                     EndTime = DateTimeOffset.UtcNow.AddHours(1),
//                     OriginalCost = 5m,
//                     Cost = 5m,
//                     DiscountAmount = 0m,
//                     Status = Status.Pending
//                 };
//                 db.Reservations.Add(reservation);
//                 db.SaveChanges();

//                 reservationId = reservation.ID;
//             }

//             var request = new HttpRequestMessage(HttpMethod.Post, "/api/Payments");
//             request.Headers.Add("Session-Token", token);
//             request.Content = JsonContent.Create(new
//             {
//                 Transaction = "it-tx-1",
//                 Amount = 5m,
//                 InitiatorId = userId,
//                 ReservationId = reservationId,
//                 Completed = true,
//                 Hash = "it-hash"
//             });

//             // Act
//             var response = await _client.SendAsync(request);

//             // Assert
//             response.StatusCode.Should().Be(HttpStatusCode.OK);

//             var bodyJson = await response.Content.ReadFromJsonAsync<JsonElement>();
//             bodyJson.TryGetProperty("createdAt", out _).Should().BeFalse();

//             var dto = await response.Content.ReadFromJsonAsync<PaymentPostDto>();
//             dto.Should().NotBeNull();
//             dto!.Transaction.Should().Be("it-tx-1");
//             dto.Amount.Should().Be(5m);
//             dto.InitiatorId.Should().Be(userId);
//             dto.ReservationId.Should().Be(reservationId);
//             dto.Completed.Should().BeTrue();
//             dto.Hash.Should().Be("it-hash");
//             dto.Id.Should().BeGreaterThan(0);
//         }
//     }
// }
