
namespace FamilyQuests.API.Models;

public class Chore
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Points { get; set; }
    public int FamilyId { get; set; }
    public int? AssignedToUserId { get; set; }
    public int CreatedByUserId { get; set; }
    public bool IsActive { get; set; }
    public string Frequency { get; set; } = "Once";
}
