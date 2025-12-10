using System;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Services;

using Xunit;

namespace Mobypark_api_v2.Tests
{
    public class PriceCalculatorTest
    {
        private static ParkingLot BaseLot() => new ParkingLot
        {
            ID = 1,
            Name = "Test Lot",
            Location = "Test",
            Capacity = 10,
            Available = 10,
            Tariff = 5.0m,
            DayTariff = 20.0m
        };

        [Fact]
        public void GracePeriod_Under3Minutes_IsFree()
        {
            var calc = new PriceCalculator();
            var lot = BaseLot();
            var start = DateTime.UtcNow;
            var end = start.AddMinutes(2);
            var res = calc.Calculate(lot, start, end);
            Assert.Equal(0m, res.Amount);
        }

        [Fact]
        public void SameDay_RoundsUpHours_ComputesCost()
        {
            var calc = new PriceCalculator();
            var lot = BaseLot();
            var start = DateTime.UtcNow;
            var end = start.AddMinutes(61); // rounds to 2 hours
            var res = calc.Calculate(lot, start, end);
            Assert.Equal(10.0m, res.Amount);
            Assert.Equal(2, res.BillableHours);
        }

        [Fact]
        public void SameDay_CappedAt_DayTariff()
        {
            var calc = new PriceCalculator();
            var lot = BaseLot();
            var start = DateTime.UtcNow;
            var end = start.AddHours(5); // 25 > 20, cap applies
            var res = calc.Calculate(lot, start, end);
            Assert.Equal(20.0m, res.Amount);
        }

        [Fact]
        public void CrossMidnight_ChargesPerDay()
        {
            var calc = new PriceCalculator();
            var lot = BaseLot();
            var start = DateTime.UtcNow.AddDays(-1).Date.AddHours(23);
            var end = DateTime.UtcNow.Date.AddHours(1);
            var res = calc.Calculate(lot, start, end);
            Assert.Equal(20.0m, res.Amount);
            Assert.Equal(1, res.BillableDays);
        }

        [Fact]
        public void MoreThan24h_RoundsToTwoDays()
        {
            var calc = new PriceCalculator();
            var lot = BaseLot();
            var start = DateTime.UtcNow;
            var end = start.AddHours(24).AddMinutes(1);
            var res = calc.Calculate(lot, start, end);
            Assert.Equal(40.0m, res.Amount);
            Assert.Equal(2, res.BillableDays);
        }
    }
}
