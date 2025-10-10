namespace Mobypark_api_v2.Models
{
    public class User
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string Rank { get; set; } = "User"; // Default rank is "User"
    }
}