namespace FamilyQuests.API.Models;

public class ChoreHistory
{
    public int Id { get; set; }
    public int ChoreId { get; set; }
    public int ChildId { get; set; }
    public string ChoreName { get; set; } = string.Empty;
    public int Points { get; set; }
    public DateTime CompletedAt { get; set; }
}