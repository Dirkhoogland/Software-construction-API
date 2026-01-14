using System;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
namespace Mobypark_api_v2.Models
{
    [ExcludeFromCodeCoverage]
    public class ReservationCreateDTO
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        public int ParkingLotId { get; set; }

        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }

        // Optional coupon entered during reservation
        public string? DiscountCode { get; set; }

    }
}