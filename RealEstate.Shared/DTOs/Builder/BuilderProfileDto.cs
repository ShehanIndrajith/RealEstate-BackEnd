namespace RealEstate.Shared.DTOs.Builder
{
    public class BuilderProfileDto
    {
        public int BuilderID { get; set; }
        public int UserID { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public string? Address { get; set; }
        public string? LogoURL { get; set; }
        public bool IsVerified { get; set; }
        public int? EstablishedYear { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string? WebsiteURL { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? Slug { get; set; }

        // Stats
        public int TotalProjects { get; set; }
        public int CompletedProjects { get; set; }
        public int OngoingProjects { get; set; }
        public double AvgRating { get; set; }
        public int ReviewCount { get; set; }
        public int TotalSales { get; set; }

        public List<string> Specialties { get; set; } = new();
        public List<BuilderAwardDto> Awards { get; set; } = new();
        public List<BuilderProjectDto> Projects { get; set; } = new();
        public List<BuilderReviewDto> Reviews { get; set; } = new();
    }

    public class BuilderAwardDto
    {
        public int AwardID { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? Year { get; set; }
        public string? Description { get; set; }
    }

    public class BuilderProjectDto
    {
        public int ProjectID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public decimal? PriceRangeStart { get; set; }
        public decimal? PriceRangeEnd { get; set; }
        public string? PriceNote { get; set; }
        public string? ProjectType { get; set; }
        public string? Status { get; set; }
        public int? UnitsTotal { get; set; }
        public int? UnitsAvailable { get; set; }
        public bool IsFeatured { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public List<ProjectMediaDto> Media { get; set; } = new();
    }

    public class ProjectMediaDto
    {
        public int MediaID { get; set; }
        public string URL { get; set; } = string.Empty;
        public string? MediaType { get; set; }
        public string? Caption { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsHero { get; set; }
    }

    public class BuilderReviewDto
    {
        public int ReviewID { get; set; }
        public string ReviewerName { get; set; } = string.Empty;
        public string? ReviewerImageURL { get; set; }
        public byte Rating { get; set; }
        public string? Title { get; set; }
        public string? Comment { get; set; }
        public int HelpfulCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
