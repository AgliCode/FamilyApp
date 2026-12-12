namespace FamilyQuests.API.Models;

public class PointsTransaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int Points { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}