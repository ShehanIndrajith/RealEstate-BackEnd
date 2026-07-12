using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Builder
{
    public class SubmitBuilderReviewRequest
    {
        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public byte Rating { get; set; }

        // Optional headline — defaults to empty string when omitted
        [MaxLength(150)]
        public string? Title { get; set; }

        [Required]
        [MinLength(10, ErrorMessage = "Comment must be at least 10 characters")]
        public string Comment { get; set; } = string.Empty;

        // Optional — falls back to the logged-in user's FullName
        public string? ReviewerName { get; set; }
    }
}
