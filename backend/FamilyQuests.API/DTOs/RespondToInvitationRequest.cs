using System.ComponentModel.DataAnnotations;

namespace FamilyQuests.API.DTOs
{
    public class RespondToInvitationRequest
    {
        public int UserId { get; set; }
        public bool Accept { get; set; }
    }
}
