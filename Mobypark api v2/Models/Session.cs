using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
namespace Mobypark_api_v2.Models
{
    public class Session
    {
        [Key]
        public required string Token { get; set; }
        public required string Username { get; set; }
        public required string Role { get; set; }

        public required string Name { get; set; }

        public DateTime DateTimeExp { get; set; }
    }

}