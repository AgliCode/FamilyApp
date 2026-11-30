using System.ComponentModel.DataAnnotations;

namespace FamilyQuests.API.DTOs;

public class RegisterUserRequest
{
    [Required]
    public string Login { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;
}