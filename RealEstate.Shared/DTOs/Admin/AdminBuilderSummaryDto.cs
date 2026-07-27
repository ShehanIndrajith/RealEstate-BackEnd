namespace RealEstate.Shared.DTOs.Admin
{
    public class AdminBuilderSummaryDto
    {
        public int BuilderID { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Location { get; set; }
        public bool IsVerified { get; set; }
        public int ProjectCount { get; set; }
    }
}
