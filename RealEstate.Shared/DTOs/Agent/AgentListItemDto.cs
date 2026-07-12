namespace RealEstate.Shared.DTOs.Agent
{
    public class AgentListItemDto
    {
        public int UserID { get; set; }
        public int AgentID { get; set; }
        public string? AgentPhoto { get; set; }
        public string AgentName { get; set; } = string.Empty;
        public string? Designation { get; set; }
        public bool IsVerified { get; set; }
        public double Rating { get; set; }
        public int ReviewCount { get; set; }
        public int PropertyCount { get; set; }
        public string? Location { get; set; }
        public List<string> ExpertiseTags { get; set; } = new();
        public string? Bio { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
