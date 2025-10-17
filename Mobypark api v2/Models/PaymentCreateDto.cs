using System;
using System.ComponentModel.DataAnnotations;
// "t_data":{"amount":5.5,"date":"2025-05-22 22:22:22","method":"ideal","issuer":"XYY910HH","bank":"ABN-NL"}}
namespace Mobypark_api_v2.Models
{
    public class PaymentCreateDto
    {
        [Required]
        [MaxLength(128)]
        public string Transaction { get; set; } = null!;

        [Required]
        [Range(0.0, double.MaxValue)]
        public decimal Amount { get; set; }

        // only the user's ID is required from the client
        [Required]
        public int InitiatorId { get; set; }

        // optional: allow client to provide created timestamp, otherwise server will set UTC now
        public DateTimeOffset? CreatedAt { get; set; }

        // optional
        public bool? Completed { get; set; }

        [MaxLength(256)]
        public string? Hash { get; set; }
    }
}