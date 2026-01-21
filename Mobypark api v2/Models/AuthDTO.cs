using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Mobypark_api_v2.Models.Enums;

[ExcludeFromCodeCoverage]
public class RegisterRequest
{
    [Required]
    [MinLength(3)]
    [MaxLength(64)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    [MaxLength(128)]
    public string Name { get; set; } = string.Empty;
    // Optional desired role; public registration is limited to Customer.
    public Role? Role { get; set; }
}
[ExcludeFromCodeCoverage]
public class LoginRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(64)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}
