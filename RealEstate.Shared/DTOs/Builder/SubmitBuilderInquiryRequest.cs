using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Builder
{
    // Body of POST /api/builders/{builderId}/inquiries (the "Contact Builder" form)
    public class SubmitBuilderInquiryRequest
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Phone { get; set; }

        // Optional: title of the project the visitor is asking about
        [MaxLength(200)]
        public string? ProjectTitle { get; set; }

        [Required]
        [MinLength(10)]
        [MaxLength(2000)]
        public string Message { get; set; } = string.Empty;
    }
}
