using System.Collections.Generic;

namespace RealEstate.Shared.DTOs.Builder
{
    public class BuilderDashboardDto
    {
        public int BuilderID { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? LogoURL { get; set; }
        public bool IsVerified { get; set; }

        public int TotalProjects { get; set; }
        public int OngoingProjects { get; set; }
        public int CompletedProjects { get; set; }
        public int InactiveProjects { get; set; }

        public int TotalSales { get; set; }
        public double AvgRating { get; set; }
        public int ReviewCount { get; set; }

        public int TotalInquiries { get; set; }
        public int NewInquiries { get; set; }

        public List<BuilderProjectListItemDto> RecentProjects { get; set; } = new();
        public List<BuilderInquiryDto> RecentInquiries { get; set; } = new();
    }
}
