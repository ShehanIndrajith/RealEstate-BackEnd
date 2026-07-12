namespace RealEstate.Shared.DTOs.Property
{
    public class PropertyInquiryDto
    {
        public int InquiryID { get; set; }
        public int PropertyID { get; set; }
        public string InquirerName { get; set; } = string.Empty;
        public string InquirerEmail { get; set; } = string.Empty;
        public string InquirerPhone { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
