using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class BillingInformation
    {
        [Key]
        public long Id { get; set; }

        // FK to Payment.Id (one-to-one)
        public long PaymentId { get; set; }

        [ForeignKey(nameof(PaymentId))]
        public Payment? Payment { get; set; }

        [Precision(18, 2)]
        public decimal Amount { get; set; }

        public DateTimeOffset Date { get; set; }

        [MaxLength(64)]
        public string? Method { get; set; }

        [MaxLength(128)]
        public string? Issuer { get; set; }

        [MaxLength(128)]
        public string? Bank { get; set; }
    }
}