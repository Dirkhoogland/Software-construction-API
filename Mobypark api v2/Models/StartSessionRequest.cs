using System.ComponentModel.DataAnnotations;

namespace Mobypark_api_v2.Models
{
    public class StartSessionRequest
    {
        [Required]
        [MaxLength(32)]
        public string LicensePlate { get; set; } = string.Empty;

        [MaxLength(64)]
        public string? DiscountCode { get; set; }
    }
}
