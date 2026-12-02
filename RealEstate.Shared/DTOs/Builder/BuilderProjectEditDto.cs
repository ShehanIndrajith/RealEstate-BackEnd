namespace RealEstate.Shared.DTOs.Builder
{
    // Everything the "Edit Project" form needs. Returned only to the owning builder (active or not).
    public class BuilderProjectEditDto
    {
        public int ProjectID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ProjectType { get; set; }
        public string? Status { get; set; }            // UI value: Ongoing / Completed / Upcoming / Paused
        public string Location { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal? PriceRangeStart { get; set; }
        public decimal? PriceRangeEnd { get; set; }
        public string? PriceNote { get; set; }
        public int? UnitsTotal { get; set; }
        public int? UnitsAvailable { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; }
        public List<ProjectMediaDto> Media { get; set; } = new();
    }
}
