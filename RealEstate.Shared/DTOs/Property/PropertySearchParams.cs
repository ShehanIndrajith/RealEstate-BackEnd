namespace RealEstate.Shared.DTOs.Property
{
    public class PropertySearchParams
    {
        public string? PropertyType { get; set; }
        public string? ListingType { get; set; }
        public string? City { get; set; }

        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        // Filter: >= value (e.g. Bedrooms >= 2)
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }

        public int? MinArea { get; set; }
        public int? MaxArea { get; set; }

        public bool? IsFeatured { get; set; }

        // "price-asc" | "price-desc" | "newest" | "oldest"  — defaults to "newest"
        public string? SortBy { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 9;
    }
}
