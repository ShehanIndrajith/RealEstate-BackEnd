using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Builder
{
    // PUT /api/builders/me/projects/{projectId} (multipart/form-data).
    // Full replacement of the editable fields: an omitted optional field is cleared.
    public class UpdateProjectRequest
    {
        [Required, MaxLength(150)] public string Title { get; set; } = string.Empty;
        [Required, MaxLength(50)]  public string ProjectType { get; set; } = string.Empty;
        [Required]                 public string Status { get; set; } = string.Empty;   // Ongoing / Completed / Upcoming / Paused
        [Required, MaxLength(255)] public string Location { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal? PriceRangeStart { get; set; }
        public decimal? PriceRangeEnd { get; set; }
        [MaxLength(100)] public string? PriceNote { get; set; }
        public int? UnitsTotal { get; set; }
        public int? UnitsAvailable { get; set; }
        public bool IsFeatured { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // Media management
        public List<IFormFile>? NewMediaFiles { get; set; }
        public string? RemoveMediaIdsJson { get; set; }   // e.g. "[3,7]"
        public int? HeroMediaId { get; set; }             // existing media to use as the cover
        public int? NewHeroMediaIndex { get; set; }       // or: index into NewMediaFiles to use as the cover
    }

    public class UpdateSpecialtiesRequest
    {
        // Full list of specialty names for the builder (replaces the current set)
        public List<string> Specialties { get; set; } = new();
    }

    public class SaveAwardRequest
    {
        [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
        [Range(1900, 2100)]        public int? Year { get; set; }
        [MaxLength(2000)]          public string? Description { get; set; }
    }
}
