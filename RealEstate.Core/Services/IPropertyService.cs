using RealEstate.Core.Entities;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Core.Services
{
    public interface IPropertyService
    {
        // --- existing ---
        Task<CreatePropertyResponse> AddPropertyAsync(CreatePropertyRequest request, int userId);
        Task<List<PropertyCardDto>> GetAllPropertiesAsync();
        Task<List<PropertyListItemDto>> GetPropertiesByListingTypeAsync(string listingType);
        Task<List<PropertyListItemDto>> GetPropertiesByPropertyTypeAsync(string propertyType);
        Task<List<PropertyListItemDto>> GetPropertiesByCityAsync(string city);
        Task<List<PropertyCardDto>> GetAllFeaturedPropertiesAsync();
        Task<List<PropertyListItemDto>> GetAllActivePropertiesbyAgentID(int agentId);
        Task<PropertyDetailsDto?> GetPropertyDetailsByIdAsync(int propertyId);
        Task<bool> DeactivatePropertyAsync(int propertyId, int userId);
        Task<List<string>> GetTopCitiesAsync(int count);
        Task<List<PropertyMedia>> GetAllMediaByPropertyIdAsync(int propertyId);
        Task<PropertyDescriptionDto?> GetPropertyDescriptionWithFeaturesAsync(int propertyId);
        Task<List<int>> GetAmenityIdsByPropertyIdAsync(int propertyId);
        Task<List<PropertyNearbyDto>> GetNearbyPlacesByPropertyIdAsync(int propertyId);

        // --- new ---
        Task UpdatePropertyAsync(int propertyId, UpdatePropertyRequest request, int userId);
        Task<PropertySearchResultDto> SearchPropertiesAsync(PropertySearchParams searchParams);
        Task<PropertyInquiryDto> SubmitInquiryAsync(int propertyId, SubmitPropertyInquiryRequest request);
    }
}
