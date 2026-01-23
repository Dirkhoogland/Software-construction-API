using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Mobypark_api_v2.Models.Enums;

namespace Mobypark_api_v2.Models
{
    public class DiscountUsage
    {
        public long Id { get; set; }

        [Required]
        public int DiscountCodeId { get; set; }
        [ForeignKey(nameof(DiscountCodeId))]
        public DiscountCode? DiscountCode { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        public int? ReservationId { get; set; }
        [ForeignKey(nameof(ReservationId))]
        public Reservation? Reservation { get; set; }

        public int? ParkingSessionId { get; set; }
        [ForeignKey(nameof(ParkingSessionId))]
        public ParkingSession? ParkingSession { get; set; }

        public DateTimeOffset UsedAt { get; set; } = DateTimeOffset.UtcNow;

        [Precision(18, 2)]
        public decimal OriginalAmount { get; set; }

        [Precision(18, 2)]
        public decimal DiscountAmount { get; set; }

        [Precision(18, 2)]
        public decimal FinalAmount { get; set; }

        public DiscountUsageStatus Status { get; set; } = DiscountUsageStatus.Reserved;
        public DateTimeOffset? ConfirmedAt { get; set; }
    }
}
