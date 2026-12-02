using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Common
{
    // PATCH /api/agents/me/inquiries/{id}/status and /api/builders/me/inquiries/{id}/status
    public class UpdateInquiryStatusRequest
    {
        // Allowed: "New", "In Progress", "Responded"
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = string.Empty;
    }

    public static class InquiryStatuses
    {
        public const string New        = "New";
        public const string InProgress = "In Progress";
        public const string Responded  = "Responded";

        public static readonly string[] All = { New, InProgress, Responded };

        // Returns the canonical spelling, or null when the value isn't allowed
        public static string? Normalize(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v)) return null;
            if (string.Equals(v, "inprogress", System.StringComparison.OrdinalIgnoreCase)) return InProgress;
            foreach (var s in All)
                if (string.Equals(s, v, System.StringComparison.OrdinalIgnoreCase)) return s;
            return null;
        }
    }

    public class PhotoUploadResponse
    {
        public string Url { get; set; } = string.Empty;
    }
}
