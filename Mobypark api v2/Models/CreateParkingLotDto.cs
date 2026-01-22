public class CreateParkingLotDto
    {
        public string Name { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; } = 0;
        public int Available { get; set; } = 0;
        public int Reserved { get; set; } = 0;
        public decimal Tariff { get; set; } = 0m;
        public decimal DayTariff { get; set; } = 0m;
    }