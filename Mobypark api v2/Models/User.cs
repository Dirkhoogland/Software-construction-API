using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Mobypark_api_v2.Models.Enums;
using System.Runtime.InteropServices;

namespace Mobypark_api_v2.Models
{
    public class User
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public required string Username { get; set; }

        [Required]
        [EmailAddress]
        public required string Email { get; set; }

        [Required]
        public required string Password { get; set; }

        // Navigation collection for payments initiated by this user
        public ICollection<Payment>? Payments { get; set; }
        //Navigation collection for reservations initiated by this user
        public ICollection<Reservation>? Reservations { get; set; }

        [Required]
        public Role Role { get; set; }

    }
}