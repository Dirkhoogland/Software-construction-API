using System.Diagnostics.CodeAnalysis;

namespace Mobypark_api_v2.Models
{
    [ExcludeFromCodeCoverage]
    public class ParkingSessionResponseDto
    {
        public ParkingSession Session { get; set; } = null!;
        public decimal Amount { get; set; }
    }
}