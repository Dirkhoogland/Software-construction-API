using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Mobypark_api_v2.Models
{
    [ExcludeFromCodeCoverage]
    public class NewVehicleDTO
    {
        public int UserId { get; set; }
        // Navigation property

        public string LicensePlate { get; set; } = string.Empty;
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Color { get; set; }
        public int? Year { get; set; }
    }
} 