namespace RealEstate.Shared.DTOs.Agent
{
    // Everything the "Edit Property" form needs. Returned only to the owning agent,
    // regardless of approval status (pending / approved / inactive).
    public class AgentPropertyEditDto
    {
        public int PropertyID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string PropertyType { get; set; } = string.Empty;
        public string ListingType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime? ExpiredAt { get; set; }
        public decimal? Price { get; set; }
        public int? AreaSqFt { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public int? Parking { get; set; }
        public int? YearBuilt { get; set; }
        public decimal? PricePerSqFt { get; set; }
        public string? Description { get; set; }
        public string AddressLine1 { get; set; } = string.Empty;
        public string? AddressLine2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string? State { get; set; }
        public string Country { get; set; } = string.Empty;
        public string? ZipCode { get; set; }
        public bool IsFeatured { get; set; }

        public List<AgentPropertyFeatureDto> Features { get; set; } = new();
        public List<int> AmenityIds { get; set; } = new();
        public List<AgentPropertyNearbyDto> NearbyPlaces { get; set; } = new();
        public List<AgentPropertyMediaDto> Media { get; set; } = new();
    }

    public class AgentPropertyFeatureDto
    {
        public string FeatureName { get; set; } = string.Empty;
        public string? FeatureDescription { get; set; }
    }

    public class AgentPropertyNearbyDto
    {
        public string PlaceName { get; set; } = string.Empty;
        public string? PlaceType { get; set; }
        public string? Distance { get; set; }
    }

    public class AgentPropertyMediaDto
    {
        public int MediaID { get; set; }
        public string MediaURL { get; set; } = string.Empty;
        public string MediaType { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
        public int DisplayOrder { get; set; }
    }
}
