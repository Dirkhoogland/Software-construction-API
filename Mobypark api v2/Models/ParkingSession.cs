using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Mobypark_api_v2.Models
{
    public class ParkingSession
    {
        public int Id { get; set; }
        public int ParkingLotId { get; set; }
        public string LicensePlate { get; set; } = null!;
        public string User { get; set; } = null!;
        public DateTime Started { get; set; }
        public DateTime? Stopped { get; set; }

        public int? DiscountCodeId { get; set; }
        [ForeignKey(nameof(DiscountCodeId))]
        public DiscountCode? DiscountCode { get; set; }

        [Precision(18, 2)]
        public decimal? OriginalAmount { get; set; }

        [Precision(18, 2)]
        public decimal? DiscountAmount { get; set; }

        [Precision(18, 2)]
        public decimal? FinalAmount { get; set; }
    }
}