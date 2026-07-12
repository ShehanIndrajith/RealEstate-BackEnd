using System;
using System.Collections.Generic;

namespace RealEstate.Shared.DTOs.Admin
{
    public class DashboardStatsDto
    {
        public int TotalProperties { get; set; }
        public int NewPropertiesThisMonth { get; set; }
        public int TotalAgents { get; set; }
        public int NewAgentsThisMonth { get; set; }
        public int TotalBuilders { get; set; }
        public int NewBuildersThisMonth { get; set; }
        public int TotalUsers { get; set; }
        public int NewUsersThisMonth { get; set; }

        public int PendingPropertiesCount { get; set; }
        public int UnverifiedAgentsCount { get; set; }
        public int UnverifiedBuildersCount { get; set; }

        public List<AdminPropertyListItemDto> RecentProperties { get; set; } = new();
        public List<AdminAgentSummaryDto> RecentAgents { get; set; } = new();
        public List<AdminBuilderSummaryDto> RecentBuilders { get; set; } = new();
    }
}
