namespace RealEstate.Shared.DTOs.Admin
{
    public class AdminAgentSummaryDto
    {
        public int AgentID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public bool IsVerified { get; set; }
        public int PropertyCount { get; set; }
    }
}
