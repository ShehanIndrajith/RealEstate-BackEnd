using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Property
{
    public class SubmitPropertyInquiryRequest
    {
        [Required]
        [MaxLength(150)]
        public string InquirerName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(150)]
        public string InquirerEmail { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string InquirerPhone { get; set; } = string.Empty;

        [Required]
        [MinLength(10)]
        [MaxLength(1000)]
        public string Message { get; set; } = string.Empty;
    }
}
