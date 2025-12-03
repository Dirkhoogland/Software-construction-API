namespace Mobypark_api_v2.Models
{
    public class ParkingSessionResponseDto
    {
        public ParkingSession Session { get; set; } = null!;
        public decimal Amount { get; set; }
    }
}