using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Mobypark_api_v2.Models.Enums;

namespace Mobypark_api_v2.Models
{
    public class DiscountCode
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(64)]
        public string Code { get; set; } = null!;

        public DiscountType Type { get; set; }

        [Range(0.0, double.MaxValue)]
        public decimal Value { get; set; }

        public DateTimeOffset ValidFrom { get; set; }
        public DateTimeOffset? ValidTo { get; set; }

        public bool IsActive { get; set; } = true;

        public int? MaxTotalUses { get; set; }
        public int? MaxUsesPerUser { get; set; }

        // Optional daily time window restriction (UTC, time-of-day)
        public TimeSpan? DailyWindowStart { get; set; }
        public TimeSpan? DailyWindowEnd { get; set; }

        public int TotalUses { get; set; } = 0;
        public decimal TotalDiscountedAmount { get; set; } = 0m;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public int? CreatedByUserId { get; set; }

        public ICollection<DiscountCodeParkingLot> AllowedParkingLots { get; set; } = new List<DiscountCodeParkingLot>();
        public ICollection<DiscountCodeAllowedUser> AllowedUsers { get; set; } = new List<DiscountCodeAllowedUser>();
        public ICollection<DiscountCodeAllowedGroup> AllowedGroups { get; set; } = new List<DiscountCodeAllowedGroup>();
        public ICollection<DiscountUsage> Usages { get; set; } = new List<DiscountUsage>();

        [Timestamp]
        public byte[]? RowVersion { get; set; }
    }
}
