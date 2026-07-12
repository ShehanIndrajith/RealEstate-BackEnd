using RealEstate.Core.Entities;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Core.Interfaces
{
    public interface IPropertyRepository
    {
        // --- existing ---
        Task<List<Property>> GetAllPropertiesAsync();
        Task<List<PropertyCardDto>> GetAllActivePropertiesAsync();
        Task<List<PropertyCardDto>> GetAllFeaturedPropertiesAsync();
        Task<List<Property>> SearchPropertiesAsync(string? propertyType, string? listingType, string? city, int? agentId);
        Task<List<string>> GetTopCitiesAsync(int count);
        Task<int> AddPropertyAsync(Property property);
        Task UpdateAsync(Property property);
        Task<List<PropertyMedia>> GetAllMediaByPropertyIdAsync(int propertyId);
        Task<PropertyDetailsDto?> GetPropertyDetailsByIdAsync(int propertyId);
        Task<PropertyDescriptionDto?> GetPropertyDescriptionWithFeaturesAsync(int propertyId);
        Task<List<int>> GetAmenityIdsByPropertyIdAsync(int propertyId);
        Task<List<PropertyNearbyDto>> GetNearbyPlacesByPropertyIdAsync(int propertyId);

        // --- new ---
        // Returns a TRACKED entity (no AsNoTracking) with all child collections loaded
        Task<Property?> GetPropertyForUpdateAsync(int propertyId);
        Task<(List<PropertyCardDto> Data, int TotalCount)> SearchPropertiesAdvancedAsync(PropertySearchParams searchParams);
        Task AddInquiryAsync(PropertyInquiry inquiry);
        Task SaveChangesAsync();
    }
}
