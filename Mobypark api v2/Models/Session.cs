using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
namespace Mobypark_api_v2.Models
{
    public class Session
    {
        public string Token { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }

        public string Name { get; set; }

        public DateTime DateTimeExp { get; set; }
    }

}