
using System.ComponentModel.DataAnnotations;

namespace FamilyQuests.API.DTOs;

public class CreateChoreRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Points { get; set; }
    public int? AssignedToUserId { get; set; }
    public int CreatedByUserId { get; set; }
}
