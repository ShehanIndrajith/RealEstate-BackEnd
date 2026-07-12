using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Agent
{
    public class SubmitAgentReviewRequest
    {
        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public byte Rating { get; set; }

        [Required]
        [MinLength(10, ErrorMessage = "Comment must be at least 10 characters")]
        public string Comment { get; set; } = string.Empty;

        // Optional — if omitted the service uses the logged-in user's full name
        public string? ReviewerName { get; set; }
    }
}
