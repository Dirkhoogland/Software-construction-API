using System;

namespace Mobypark_api_v2.Models
{
    public class PaymentDto
    {
        public long Id { get; set; }
        public string Transaction { get; set; } = null!;
        public decimal Amount { get; set; }
        public int? InitiatorId { get; set; }
        public int? ReservationId { get; set; }
        public int? ParkingSessionId { get; set; }
        public string? InitiatorUsername { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public bool Completed { get; set; }
        public string? Hash { get; set; }
    }
}