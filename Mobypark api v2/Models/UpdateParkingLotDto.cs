// Nullable DTO for updates � fields that are null or detected as "default" will be skipped during update
public class UpdateParkingLotDto
{
        public string? Name { get; set; }
        public string? Location { get; set; }
        public int? Capacity { get; set; }
        public int? Available { get; set; }
        public int? Reserved { get; set; }
        public decimal? Tariff { get; set; }
        public decimal? DayTariff { get; set; }
}