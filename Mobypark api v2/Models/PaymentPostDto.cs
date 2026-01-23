namespace Mobypark_api_v2.Models
{
    public class PaymentPostDto
    {
        public long Id { get; set; }
        public string Transaction { get; set; } = null!;
        public decimal Amount { get; set; }

        // Pricing context from the paid reservation
        public decimal? OriginalCost { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? FinalAmount { get; set; }

        public int? InitiatorId { get; set; }
        public int? ReservationId { get; set; }
        public int? ParkingSessionId { get; set; }
        public string? InitiatorUsername { get; set; }
        public bool Completed { get; set; }
        public string? Hash { get; set; }
    }
}
