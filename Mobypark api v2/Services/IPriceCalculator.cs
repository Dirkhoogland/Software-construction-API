using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Services
{
    public interface IPriceCalculator
    {
        PriceResult Calculate(ParkingLot lot, DateTime startedUtc, DateTime? endedUtc = null);
    }
    public record PriceResult(decimal Amount, int BillableHours, int BillableDays, TimeSpan Duration, bool IsGraceFree);
}