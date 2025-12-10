using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mobypark_api_v2.Models
{
    public class ParkingLot
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public required string Name { get; set; }

        [Required]
        public required string Location { get; set; }

        [Required]
        public int Capacity { get; set; }

        [Required]
        public int Available { get; set; }

        public int Reserved { get; set; }

        public ICollection<Reservation>? Reservations { get; set; }

        [Required]
        [Column(TypeName = "decimal(8,2)")]
        public decimal Tariff { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal DayTariff { get; set; }

        // Soft delete flag
        public bool IsDeleted { get; set; } = false;
    }
}