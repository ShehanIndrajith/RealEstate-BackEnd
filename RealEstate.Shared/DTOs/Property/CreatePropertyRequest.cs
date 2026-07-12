using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Property
{
    public class CreatePropertyRequest
    {
        [Required] public string Title { get; set; }
        [Required] public string PropertyType { get; set; }   // House / Apartment / Land / Commercial
        [Required] public string ListingType { get; set; }    // Rent / Sale
        [Required] public string AddressLine1 { get; set; }
        [Required] public string City { get; set; }
        [Required] public string Country { get; set; }

        public decimal? Price { get; set; }
        public int? AreaSqFt { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public int? Parking { get; set; }
        public string? Description { get; set; }
        public string? AddressLine2 { get; set; }
        public string? State { get; set; }
        public string? ZipCode { get; set; }
        public bool IsFeatured { get; set; } = false;
        public decimal? PricePerSqFt { get; set; }
        public int? YearBuilt { get; set; }

        // Property images / videos uploaded via multipart form
        public List<IFormFile>? MediaFiles { get; set; }
        // Zero-based index of the primary image in MediaFiles (defaults to first)
        public int PrimaryMediaIndex { get; set; } = 0;

        // JSON-serialised arrays sent as form fields
        // e.g. '[{"featureName":"Pool","featureDescription":"Large pool"}]'
        public string? FeaturesJson { get; set; }
        // e.g. '[1,3,7]'
        public string? AmenityIdsJson { get; set; }
        // e.g. '[{"placeName":"School","placeType":"Education","distance":"500m"}]'
        public string? NearbyPlacesJson { get; set; }
    }

    public class PropertyFeatureRequest
    {
        public string FeatureName { get; set; }
        public string? FeatureDescription { get; set; }
    }

    public class PropertyNearbyRequest
    {
        public string PlaceName { get; set; }
        public string PlaceType { get; set; }
        public string Distance { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
    }
}
