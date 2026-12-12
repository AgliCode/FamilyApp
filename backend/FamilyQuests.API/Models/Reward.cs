namespace FamilyQuests.API.Models;

public class Reward
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Points { get; set; }
    public int FamilyId { get; set; }
    public bool IsActive { get; set; }
}