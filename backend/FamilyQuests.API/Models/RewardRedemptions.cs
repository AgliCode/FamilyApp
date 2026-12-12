namespace FamilyQuests.API.Models;

public class RewardRedemption
{
    public int Id { get; set; }
    public int RewardId { get; set; }
    public int ChildId { get; set; }
    public int PointsSpent { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime RequestedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}