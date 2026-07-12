namespace RealEstate.Shared.DTOs.Builder
{
    public class BuilderListItemDto
    {
        public int BuilderID { get; set; }
        public int UserID { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public string? LogoURL { get; set; }
        public bool IsVerified { get; set; }
        public int? EstablishedYear { get; set; }
        public int TotalProjects { get; set; }
        public int CompletedProjects { get; set; }
        public int OngoingProjects { get; set; }
        public double AvgRating { get; set; }
        public int ReviewCount { get; set; }
        public List<string> Specialties { get; set; } = new();
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string? WebsiteURL { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
