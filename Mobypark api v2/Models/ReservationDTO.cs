using System;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
namespace Mobypark_api_v2.Models
{
    [ExcludeFromCodeCoverage]
    public class ReservationDTO
    {
        public int ID { get; set; }

        public int UserId { get; set; }
        public string? Username { get; set; }

        public int ParkingLotId { get; set; }
        public string? ParkingLotName { get; set; }

        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }

        public Status Status { get; set; } = Status.Pending;

        public DateTime CreatedAt { get; set; }

        public decimal Cost { get; set; }

        public decimal? OriginalCost { get; set; }
        public string? DiscountCode { get; set; }
        public decimal DiscountAmount { get; set; }
    }
}