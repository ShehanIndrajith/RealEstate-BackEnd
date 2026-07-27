using System.Collections.Generic;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Shared.DTOs.Agent
{
    public class AgentDashboardDto
    {
        public int AgentID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? ProfilePictureURL { get; set; }
        public bool IsVerified { get; set; }

        public int TotalProperties { get; set; }
        public int ActiveProperties { get; set; }
        public int PendingProperties { get; set; }
        public int InactiveProperties { get; set; }

        public int TotalSales { get; set; }
        public decimal AvgRating { get; set; }
        public int ReviewCount { get; set; }

        public int TotalInquiries { get; set; }
        public int NewInquiries { get; set; }

        public List<PropertyListItemDto> RecentProperties { get; set; } = new();
        public List<AgentInquiryDto> RecentInquiries { get; set; } = new();
    }
}
