public class VehicleOverviewDto
    {
        public string LicensePlate { get; set; } = string.Empty;
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Color { get; set; }
        public int? Year { get; set; }
        public DateTime RegisteredAt { get; set; }
    }