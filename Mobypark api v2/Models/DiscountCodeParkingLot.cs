using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class DiscountCodeParkingLot
    {
        public int DiscountCodeId { get; set; }
        [ForeignKey(nameof(DiscountCodeId))]
        public DiscountCode? DiscountCode { get; set; }

        public int ParkingLotId { get; set; }
        [ForeignKey(nameof(ParkingLotId))]
        public ParkingLot? ParkingLot { get; set; }
    }
}
