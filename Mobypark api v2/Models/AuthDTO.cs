using System.Diagnostics.CodeAnalysis;
using Mobypark_api_v2.Models.Enums;

[ExcludeFromCodeCoverage]
public class RegisterRequest
{
    public string Username { get; set; }
    public string Password { get; set; }
    public string Name { get; set; }
    // Optional desired role; public registration is limited to Customer.
    public Role? Role { get; set; }
}
[ExcludeFromCodeCoverage]
public class LoginRequest
{
    public string Username { get; set; }
    public string Password { get; set; }
}
