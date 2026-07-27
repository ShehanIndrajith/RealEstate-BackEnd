using System;

namespace RealEstate.Shared.DTOs.Admin
{
    public class AdminReviewListItemDto
    {
        public int ReviewID { get; set; }
        public string TargetType { get; set; } = string.Empty; // "Agent" | "Builder"
        public int TargetID { get; set; }
        public string TargetName { get; set; } = string.Empty;
        public string ReviewerName { get; set; } = string.Empty;
        public string? ReviewerEmail { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
