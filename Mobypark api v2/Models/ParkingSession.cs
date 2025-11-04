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
    }
}