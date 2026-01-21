using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.InteropServices;
using System.Diagnostics.CodeAnalysis;

namespace Mobypark_api_v2.Models
{
    
    [ExcludeFromCodeCoverage]
    public class VehicleEditDTO
    {
        [Range(1, int.MaxValue)]
        public int ID { get; set; }
        // Foreign key property
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }
        // Navigation property
        [Required]
        [MaxLength(20)]
        public string LicensePlate { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Make { get; set; }

        [MaxLength(50)]
        public string? Model { get; set; }

        [MaxLength(30)]
        public string? Color { get; set; }

        [Range(1886, 3000)]
        public int? Year { get; set; }
        public override string ToString() => $"ID: {ID},\nOwnerId: {UserId},\nLicensePlate: {LicensePlate},\nMake: {Make},\nModel: {Model},\nColor: {Color},\nYear: {Year}";
    }
} 