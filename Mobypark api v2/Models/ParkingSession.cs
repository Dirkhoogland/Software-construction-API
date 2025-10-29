using System;

namespace ParkingAPI.Models
{
    public class ParkingSession
    {
        public int Id { get; set; }
        public string LicensePlate { get; set; } = string.Empty;
        public DateTime Started { get; set; } = DateTime.UtcNow;
        public DateTime? Stopped { get; set; }
        public string User { get; set; } = string.Empty;
        public int ParkingLotId { get; set; }
    }
}
