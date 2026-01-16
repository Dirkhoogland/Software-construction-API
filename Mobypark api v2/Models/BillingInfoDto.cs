using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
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
