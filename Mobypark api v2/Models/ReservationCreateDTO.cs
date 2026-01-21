using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
namespace Mobypark_api_v2.Models
{
    [ExcludeFromCodeCoverage]
    public class ReservationCreateDTO : IValidatableObject
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int ParkingLotId { get; set; }

        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }

        // Optional coupon entered during reservation
        public string? DiscountCode { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StartTime == default)
                yield return new ValidationResult("StartTime is required", new[] { nameof(StartTime) });

            if (EndTime == default)
                yield return new ValidationResult("EndTime is required", new[] { nameof(EndTime) });

            if (StartTime != default && EndTime != default && EndTime <= StartTime)
                yield return new ValidationResult("EndTime must be after StartTime", new[] { nameof(EndTime) });
        }

    }
}