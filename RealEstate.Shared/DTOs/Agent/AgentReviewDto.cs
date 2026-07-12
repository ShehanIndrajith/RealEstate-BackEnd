namespace RealEstate.Shared.DTOs.Agent
{
    public class AgentReviewDto
    {
        public int ReviewID { get; set; }
        public string ReviewerName { get; set; } = string.Empty;
        public string? ReviewerImage { get; set; }
        public byte Rating { get; set; }
        public string? Comment { get; set; }
        public int HelpfulCount { get; set; }
        public DateTime ReviewDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
