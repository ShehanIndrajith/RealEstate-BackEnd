using System;

namespace RealEstate.Shared.DTOs.Agent
{
    public class AgentInquiryDto
    {
        public int InquiryID { get; set; }
        public int PropertyID { get; set; }
        public string PropertyTitle { get; set; } = string.Empty;
        public string InquirerName { get; set; } = string.Empty;
        public string InquirerEmail { get; set; } = string.Empty;
        public string InquirerPhone { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
