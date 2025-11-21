using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.InteropServices;

namespace Mobypark_api_v2.Models
{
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
    public class VehicleEditDTO
    {
        public int ID { get; set; }
        // Foreign key property
        public int UserId { get; set; }
        // Navigation property
        public string LicensePlate { get; set; } = string.Empty;
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Color { get; set; }
        public int? Year { get; set; }
        public override string ToString() => $"ID: {ID},\nOwnerId: {UserId},\nLicensePlate: {LicensePlate},\nMake: {Make},\nModel: {Model},\nColor: {Color},\nYear: {Year}";
    }
} 