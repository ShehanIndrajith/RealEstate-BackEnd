using System;

namespace RealEstate.Shared.DTOs.Admin
{
    public class AdminPropertyListItemDto
    {
        public int PropertyID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string? City { get; set; }
        public decimal? Price { get; set; }
        public string ListingType { get; set; } = string.Empty;
        public int? AgentID { get; set; }
        public string? AgentName { get; set; }

        // Normalized for the admin UI: "active" | "pending" | "rejected"
        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
