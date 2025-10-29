namespace Mobypark_api_v2.Models
{
    public class User
    {
        public int Id { get; set; }            // Primary key
        public string Username { get; set; }   = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Name { get; set; }       = string.Empty;
        public string Role { get; set; }       = "USER";
    }
}
