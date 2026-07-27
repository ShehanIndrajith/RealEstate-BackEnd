using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Shared.DTOs.Agent
{
    public class AgentProfileDto
    {
        // Identity
        public int AgentID { get; set; }
        public int UserID { get; set; }

        // From User
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? WhatsAppNumber { get; set; }
        public string? ProfilePictureURL { get; set; }

        // From Agent
        public string? Bio { get; set; }
        public string? Location { get; set; }
        public int? ExperienceYears { get; set; }
        public string? NationalRanking { get; set; }
        public bool IsVerified { get; set; }

        // From AgentStats
        public int TotalPropertiesListed { get; set; }
        public int TotalSales { get; set; }
        public decimal AvgRating { get; set; }
        public int YearsExperience { get; set; }

        // Computed / related
        public int ReviewCount { get; set; }
        public List<string> ExpertiseTags { get; set; } = new();
        public List<PropertyCardDto> Properties { get; set; } = new();
        public List<AgentReviewDto> Reviews { get; set; } = new();
    }
}
