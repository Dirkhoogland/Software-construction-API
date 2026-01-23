using System;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
namespace Mobypark_api_v2.Models
{
    [ExcludeFromCodeCoverage]
    public class PaymentCreateDto
    {
        [Required]
        [MaxLength(128)]
        public string Transaction { get; set; } = null!;

        // For reservation payments: if provided, must match the reservation cost.
        // For parking-session payments: if omitted, the server computes the amount.
        [Range(0.0, double.MaxValue)]
        public decimal? Amount { get; set; }

        // only the user's ID is required from the client
        [Range(1, int.MaxValue)]
        public int? InitiatorId { get; set; }

        // Exactly one of ReservationId or ParkingSessionId must be provided.
        [Range(1, int.MaxValue)]
        public int? ReservationId { get; set; }

        [Range(1, int.MaxValue)]
        public int? ParkingSessionId { get; set; }

        // optional
        public bool? Completed { get; set; }

        [MaxLength(256)]
        public string? Hash { get; set; }
    }
}