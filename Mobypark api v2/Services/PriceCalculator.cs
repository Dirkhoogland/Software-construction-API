
using Mobypark_api_v2.Models;

namespace Mobypark_api_v2.Services
{
    public class PriceCalculator : IPriceCalculator
    {
        public PriceResult Calculate(ParkingLot lot, DateTime startedUtc, DateTime? endedUtc = null)
        {
            var end = endedUtc ?? DateTime.UtcNow;
            var duration = end - startedUtc;
            var totalSeconds = duration.TotalSeconds;

            // Grace period: < 180 seconds (3 minutes) is free
            if (totalSeconds < 180)
            {
                return new PriceResult(0m, 0, 0, duration, true);
            }

            // Check if session crosses a calendar day boundary
            // Python logic: if end.date() > start.date() -> charge full day tariff * (diff.days + 1)
            bool crossesDay = end.Date > startedUtc.Date;

            decimal finalPrice;
            int billableHours = 0;
            int billableDays = 0;

            if (crossesDay)
            {
                // Multi-day logic:
                // Python: days = (end - start).days + 1
                // Price = days * day_tariff
                billableDays = duration.Days + 1;
                
                // If DayTariff is 0, fallback or free? Assuming DayTariff is set.
                finalPrice = billableDays * lot.DayTariff;
            }
            else
            {
                // Same-day logic:
                // Hours = ceil(total_seconds / 3600)
                billableHours = (int)Math.Ceiling(totalSeconds / 3600.0);
                
                decimal hourlyCost = billableHours * lot.Tariff;

                // Cap at DayTariff if configured and exceeded
                if (lot.DayTariff > 0 && hourlyCost > lot.DayTariff)
                {
                    finalPrice = lot.DayTariff;
                }
                else
                {
                    finalPrice = hourlyCost;
                }
            }

            return new PriceResult(finalPrice, billableHours, billableDays, duration, false);
        }
    }
}