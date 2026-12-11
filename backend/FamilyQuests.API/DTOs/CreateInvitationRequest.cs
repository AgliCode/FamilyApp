
using System.ComponentModel.DataAnnotations;

namespace FamilyQuests.API.DTOs;

public class CreateInvitationRequest
{
    [Required]
    public int InvitedUserId { get; set; }

    [Required]
    public int InvitedByUserId { get; set; }
}
