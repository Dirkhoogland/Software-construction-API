using System;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;

namespace Mobypark_api_v2.Tests
{
    public class PriceCalculatorTest
    {
        public static void Run()
        {
            var calc = new PriceCalculator();
            var lot = new ParkingLot 
            { 
                ID = 1, 
                Name = "Test Lot", 
                Location = "Test", 
                Capacity = 10, 
                Available = 10, 
                Tariff = 5.0m, 
                DayTariff = 20.0m 
            };

            Console.WriteLine("--- Price Calculator Tests ---");

            // Test 1: Grace period (< 3 mins)
            var start = DateTime.UtcNow;
            var endGrace = start.AddMinutes(2);
            var resGrace = calc.Calculate(lot, start, endGrace);
            Console.WriteLine($"Grace Period (2m): Expected 0, Got {resGrace.Amount} (IsGraceFree: {resGrace.IsGraceFree})");

            // Test 2: 1 Hour (Same day)
            var end1h = start.AddMinutes(61); // 1h 1m -> rounds to 2h? Python logic: ceil(total_seconds/3600)
            // 61 mins = 3660s. 3660/3600 = 1.016 -> ceil -> 2 hours.
            // Cost = 2 * 5 = 10.
            var res1h = calc.Calculate(lot, start, end1h);
            Console.WriteLine($"1h 1m: Expected 10.0, Got {res1h.Amount} (Hours: {res1h.BillableHours})");

            // Test 3: Day Cap (Same day, long duration)
            var end5h = start.AddHours(5); // 5 * 5 = 25 > 20 (DayTariff)
            var resCap = calc.Calculate(lot, start, end5h);
            Console.WriteLine($"5h (Day Cap): Expected 20.0, Got {resCap.Amount} (Hours: {resCap.BillableHours})");

            // Test 4: Multi-day (Crosses midnight)
            var startYesterday = DateTime.UtcNow.AddDays(-1).Date.AddHours(23); // Yesterday 23:00
            var endToday = DateTime.UtcNow.Date.AddHours(1); // Today 01:00
            // Duration = 2 hours. But crosses day boundary.
            // Python logic: days = (end - start).days + 1.
            // (Today 01:00 - Yesterday 23:00) = 2 hours. .Days = 0. +1 = 1 day?
            // Wait, Python (end.date() > start.date()) -> True.
            // diff.days for 2 hours is 0. So (0 + 1) = 1 day charged?
            // Let's check logic: billableDays = duration.Days + 1.
            // TimeSpan.Days is only full days (24h chunks). So 2h duration -> 0 days.
            // So billableDays = 1. Cost = 1 * 20 = 20.
            var resMulti = calc.Calculate(lot, startYesterday, endToday);
            Console.WriteLine($"Multi-day (2h across midnight): Expected 20.0, Got {resMulti.Amount} (Days: {resMulti.BillableDays})");

            // Test 5: Full 24h + 1m (2 days)
            var end24h1m = start.AddHours(24).AddMinutes(1);
            // Duration.Days = 1. +1 = 2 days.
            // Cost = 2 * 20 = 40.
            var res2Days = calc.Calculate(lot, start, end24h1m);
            Console.WriteLine($"24h 1m: Expected 40.0, Got {res2Days.Amount} (Days: {res2Days.BillableDays})");
        }
    }
}
