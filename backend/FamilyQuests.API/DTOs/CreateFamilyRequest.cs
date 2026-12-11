using System.ComponentModel.DataAnnotations;

namespace FamilyQuests.API.DTOs;

public class CreateFamilyRequest{

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public int CreatedByUserId { get; set; }
}