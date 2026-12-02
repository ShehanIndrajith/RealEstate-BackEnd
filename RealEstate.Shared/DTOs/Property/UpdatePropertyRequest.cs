using Microsoft.AspNetCore.Http;

using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Property
{
    public class UpdatePropertyRequest
    {
        // All nullable — only non-null values overwrite the existing field
        public string? Title { get; set; }
        public string? PropertyType { get; set; }
        public string? ListingType { get; set; }
        [DisplayFormat(ConvertEmptyStringToNull = false)] // "" clears the field; null leaves it unchanged
        public string? Description { get; set; }

        public string? AddressLine1 { get; set; }
        [DisplayFormat(ConvertEmptyStringToNull = false)] // "" clears the field; null leaves it unchanged
        public string? AddressLine2 { get; set; }
        public string? City { get; set; }
        [DisplayFormat(ConvertEmptyStringToNull = false)] // "" clears the field; null leaves it unchanged
        public string? State { get; set; }
        public string? Country { get; set; }
        [DisplayFormat(ConvertEmptyStringToNull = false)] // "" clears the field; null leaves it unchanged
        public string? ZipCode { get; set; }

        public decimal? Price { get; set; }
        public int? AreaSqFt { get; set; }
        public int? Bedrooms { get; set; }
        public int? Bathrooms { get; set; }
        public int? Parking { get; set; }
        public int? YearBuilt { get; set; }
        public decimal? PricePerSqFt { get; set; }
        public bool? IsFeatured { get; set; }

        // If provided (even as "[]"), replaces the existing collection entirely
        public string? FeaturesJson { get; set; }
        public string? AmenityIdsJson { get; set; }
        public string? NearbyPlacesJson { get; set; }

        // Media management
        public List<IFormFile>? NewMediaFiles { get; set; }
        // JSON array of existing MediaIDs to delete, e.g. "[3,7,12]"
        public string? RemoveMediaIdsJson { get; set; }
        // Existing MediaID to promote as the new primary image (clears all other primaries)
        public int? NewPrimaryMediaId { get; set; }
        // Zero-based index into NewMediaFiles to set as primary (used when uploading new media)
        // Only applied when sent; previously it defaulted to 0, so adding photos while editing
        // silently replaced the existing cover with the first new photo.
        public int? NewPrimaryMediaIndex { get; set; }
    }
}
