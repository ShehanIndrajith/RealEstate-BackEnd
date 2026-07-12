using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Identity;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Repositories;
using RealEstate.Shared.DTOs.Property;
using RealEstate.Shared.DTOs.User;

namespace RealEstate.Infrastructure.Services
{
    public class PropertyService : IPropertyService
    {
        private readonly IPropertyRepository _propertyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IAgentRepository _agentRepository;
        private readonly ICloudinaryService _cloudinaryService;
        public PropertyService(
            IPropertyRepository propertyRepository,
            IUserRepository userRepository,
            IAgentRepository agentRepository,
            ICloudinaryService cloudinaryService)
        {
            _propertyRepository = propertyRepository;
            _userRepository = userRepository;
            _agentRepository = agentRepository;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<CreatePropertyResponse> AddPropertyAsync(CreatePropertyRequest request, int userId)
        {
            var allowedTypes = new[] { "House", "Apartment", "Land", "Commercial" };
            if (!allowedTypes.Any(t => string.Equals(t, request.PropertyType, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Invalid PropertyType. Allowed values: House, Apartment, Land, Commercial");

            var allowedListingTypes = new[] { "Rent", "Sale" };
            if (!allowedListingTypes.Any(t => string.Equals(t, request.ListingType, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Invalid ListingType. Allowed values: Rent, Sale");

            var agent = await _agentRepository.GetByUserIdAsync(userId);
            if (agent == null)
                throw new Exception("Agent profile not found for this user");

            // Upload each media file to Cloudinary
            var mediaList = new List<PropertyMedia>();
            if (request.MediaFiles != null && request.MediaFiles.Count > 0)
            {
                for (int i = 0; i < request.MediaFiles.Count; i++)
                {
                    var url = await _cloudinaryService.UploadImageAsync(
                        request.MediaFiles[i], "properties/media");

                    mediaList.Add(new PropertyMedia
                    {
                        MediaType = "Image",
                        MediaURL = url,
                        IsPrimary = i == request.PrimaryMediaIndex,
                        DisplayOrder = i + 1,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Parse optional JSON fields
            var features = new List<PropertyFeatures>();
            if (!string.IsNullOrWhiteSpace(request.FeaturesJson))
            {
                var parsed = JsonSerializer.Deserialize<List<PropertyFeatureRequest>>(
                    request.FeaturesJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (parsed != null)
                    features = parsed.Select(f => new PropertyFeatures
                    {
                        FeatureName = f.FeatureName,
                        FeatureDescription = f.FeatureDescription ?? string.Empty,
                        CreatedAt = DateTime.UtcNow
                    }).ToList();
            }

            var amenities = new List<PropertyAmenities>();
            if (!string.IsNullOrWhiteSpace(request.AmenityIdsJson))
            {
                var ids = JsonSerializer.Deserialize<List<int>>(request.AmenityIdsJson);
                if (ids != null)
                    amenities = ids.Select(id => new PropertyAmenities { AmenityID = id }).ToList();
            }

            var nearby = new List<PropertyNearby>();
            if (!string.IsNullOrWhiteSpace(request.NearbyPlacesJson))
            {
                var parsed = JsonSerializer.Deserialize<List<PropertyNearbyRequest>>(
                    request.NearbyPlacesJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (parsed != null)
                    nearby = parsed.Select(n => new PropertyNearby
                    {
                        PlaceName = n.PlaceName,
                        PlaceType = n.PlaceType,
                        Distance = n.Distance,
                        Latitude = n.Latitude,
                        Longitude = n.Longitude,
                        CreatedAt = DateTime.UtcNow
                    }).ToList();
            }

            var now = DateTime.UtcNow;
            var property = new Property
            {
                AgentID = agent.AgentID,
                Title = request.Title,
                PropertyType = request.PropertyType,
                Status = "Pending",
                ListingType = request.ListingType,
                Price = request.Price,
                AreaSqFt = request.AreaSqFt,
                Bedrooms = request.Bedrooms,
                Bathrooms = request.Bathrooms,
                Parking = request.Parking,
                Description = request.Description,
                AddressLine1 = request.AddressLine1,
                AddressLine2 = request.AddressLine2,
                City = request.City,
                State = request.State,
                Country = request.Country,
                ZipCode = request.ZipCode,
                IsFeatured = request.IsFeatured,
                PricePerSqFt = request.PricePerSqFt,
                YearBuilt = request.YearBuilt,
                IsVerified = false,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now,
                PropertyMedia = mediaList,
                PropertyFeatures = features,
                PropertyAmenities = amenities,
                PropertyNearby = nearby
            };

            var propertyId = await _propertyRepository.AddPropertyAsync(property);

            return new CreatePropertyResponse
            {
                PropertyId = propertyId,
                Title = property.Title,
                Status = property.Status,
                CreatedAt = property.CreatedAt
            };
        }

        public async Task<List<PropertyCardDto>> GetAllPropertiesAsync()
        {
            return await _propertyRepository.GetAllActivePropertiesAsync();

        }

        public async Task<List<PropertyListItemDto>> GetPropertiesByListingTypeAsync(string listingType)
        {
            if (string.IsNullOrWhiteSpace(listingType))
            {
                return new List<PropertyListItemDto>();
            }

            var properties = await _propertyRepository.SearchPropertiesAsync(null, listingType, null,0);

            return MapProperties(properties);
        }

        public async Task<List<PropertyListItemDto>> GetPropertiesByPropertyTypeAsync(string propertyType)
        {
            if (string.IsNullOrWhiteSpace(propertyType))
            {
                return new List<PropertyListItemDto>();
            }

            var allowedTypes = new[] { "House", "Apartment", "Land", "Commercial" };
            var isAllowed = allowedTypes.Any(t => string.Equals(t, propertyType, StringComparison.OrdinalIgnoreCase));
            if (!isAllowed)
            {
                return new List<PropertyListItemDto>();
            }

            var properties = await _propertyRepository.SearchPropertiesAsync(propertyType,null,null, 0);

            return MapProperties(properties);
        }

        public async Task<List<PropertyListItemDto>> GetPropertiesByCityAsync(string city)
        {
            if (string.IsNullOrWhiteSpace(city))
            {
                return new List<PropertyListItemDto>();
            }

            var properties = await _propertyRepository.SearchPropertiesAsync(null, null, city, 0);

            return MapProperties(properties);
        }

        public async Task<List<PropertyCardDto>> GetAllFeaturedPropertiesAsync()
        {
            return await _propertyRepository.GetAllFeaturedPropertiesAsync();
        }

        public async Task<List<PropertyListItemDto>> GetAllActivePropertiesbyAgentID(int agentId)
        {
            if (agentId <= 0)
            {
                return new List<PropertyListItemDto>();
            }
             var properties = await _propertyRepository.SearchPropertiesAsync(null,null,null,agentId);
            return MapProperties(properties);
        }

        public Task<PropertyDetailsDto?> GetPropertyDetailsByIdAsync(int propertyId)
        {
            return _propertyRepository.GetPropertyDetailsByIdAsync(propertyId);
        }

        public async Task<bool> DeactivatePropertyAsync(int propertyId, int userId)
        {
            if (propertyId <= 0)
            {
                return false;
            }

            var property = await _propertyRepository.GetPropertyForUpdateAsync(propertyId);
            if (property == null)
            {
                return false;
            }

            var agent = await _agentRepository.GetByUserIdAsync(userId);
            if (agent == null || property.AgentID != agent.AgentID)
                throw new UnauthorizedAccessException("You do not own this property");

            property.IsActive = false;
            property.ExpiredAt = DateTime.UtcNow;

            await _propertyRepository.SaveChangesAsync();
            return true;
        }

        public async Task<List<string>> GetTopCitiesAsync(int count)
        {
            if (count <= 0) return new List<string>();
            return await _propertyRepository.GetTopCitiesAsync(count);
        }

        private static List<PropertyListItemDto> MapProperties(IEnumerable<Property> properties)
        {
            return properties.Select(p => new PropertyListItemDto
            {
                PropertyID = p.PropertyID,
                AgentID = p.AgentID,
                Title = p.Title,
                PropertyType = p.PropertyType,
                Status = p.Status,
                ListingType = p.ListingType,
                Price = p.Price,
                AreaSqFt = p.AreaSqFt,
                Bedrooms = p.Bedrooms,
                Bathrooms = p.Bathrooms,
                Parking = p.Parking,
                Description = p.Description,
                AddressLine1 = p.AddressLine1,
                AddressLine2 = p.AddressLine2,
                City = p.City,
                State = p.State,
                Country = p.Country,
                ZipCode = p.ZipCode,
                IsFeatured = p.IsFeatured,
                PricePerSqFt = p.PricePerSqFt,
                YearBuilt = p.YearBuilt,
                IsVerified = p.IsVerified,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                ExpiredAt = p.ExpiredAt,
                Agent = p.Agent == null ? null : new AgentDto
                {
                    AgentID = p.Agent.AgentID,
                    Bio = p.Agent.Bio,
                    Location = p.Agent.Location,
                    ExperienceYears = p.Agent.ExperienceYears,
                    IsVerified = p.Agent.IsVerified,
                    Stats = p.Agent.AgentStats == null ? null : new AgentStatsDto
                    {
                        TotalPropertyListed = p.Agent.AgentStats.TotalPropertiesListed,
                        TotalSales = p.Agent.AgentStats.TotalSales,
                        AvgRating = p.Agent.AgentStats.AvgRating,
                        YearsExperience = p.Agent.AgentStats.YearsExperience
                    },
                    Expertise = p.Agent.AgentExpertise == null ? null : p.Agent.AgentExpertise
                        .Select(e => new AgentExpertiseDto { Name = e.Name })
                        .ToList()
                }
            }).ToList();
        }

        public Task<List<PropertyMedia>> GetAllMediaByPropertyIdAsync(int propertyId)
        {
            return _propertyRepository.GetAllMediaByPropertyIdAsync(propertyId);
        }

        public Task<PropertyDescriptionDto?> GetPropertyDescriptionWithFeaturesAsync(int propertyId)
        {
            return _propertyRepository.GetPropertyDescriptionWithFeaturesAsync(propertyId);
        }

        public Task<List<int>> GetAmenityIdsByPropertyIdAsync(int propertyId)
        {
            return _propertyRepository.GetAmenityIdsByPropertyIdAsync(propertyId);
        }

        public Task<List<PropertyNearbyDto>> GetNearbyPlacesByPropertyIdAsync(int propertyId)
        {
            return _propertyRepository.GetNearbyPlacesByPropertyIdAsync(propertyId);
        }

        public async Task UpdatePropertyAsync(int propertyId, UpdatePropertyRequest request, int userId)
        {
            var agent = await _agentRepository.GetByUserIdAsync(userId)
                ?? throw new KeyNotFoundException("Agent profile not found for this user");

            var property = await _propertyRepository.GetPropertyForUpdateAsync(propertyId)
                ?? throw new KeyNotFoundException("Property not found");

            if (property.AgentID != agent.AgentID)
                throw new UnauthorizedAccessException("You do not own this property");

            // --- scalar fields (only overwrite if provided) ---
            var allowedTypes        = new[] { "House", "Apartment", "Villa", "Land", "Commercial" };
            var allowedListingTypes = new[] { "Rent", "Sale" };

            if (request.Title         != null) property.Title         = request.Title;
            if (request.Description   != null) property.Description   = request.Description;
            if (request.AddressLine1  != null) property.AddressLine1  = request.AddressLine1;
            if (request.AddressLine2  != null) property.AddressLine2  = request.AddressLine2;
            if (request.City          != null) property.City          = request.City;
            if (request.State         != null) property.State         = request.State;
            if (request.Country       != null) property.Country       = request.Country;
            if (request.ZipCode       != null) property.ZipCode       = request.ZipCode;
            if (request.Price         != null) property.Price         = request.Price;
            if (request.AreaSqFt      != null) property.AreaSqFt      = request.AreaSqFt;
            if (request.Bedrooms      != null) property.Bedrooms      = request.Bedrooms;
            if (request.Bathrooms     != null) property.Bathrooms     = request.Bathrooms;
            if (request.Parking       != null) property.Parking       = request.Parking;
            if (request.YearBuilt     != null) property.YearBuilt     = request.YearBuilt;
            if (request.PricePerSqFt  != null) property.PricePerSqFt  = request.PricePerSqFt;
            if (request.IsFeatured    != null) property.IsFeatured    = request.IsFeatured.Value;

            if (request.PropertyType != null)
            {
                if (!allowedTypes.Any(t => string.Equals(t, request.PropertyType, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException($"Invalid PropertyType. Allowed: {string.Join(", ", allowedTypes)}");
                property.PropertyType = request.PropertyType;
            }

            if (request.ListingType != null)
            {
                if (!allowedListingTypes.Any(t => string.Equals(t, request.ListingType, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Invalid ListingType. Allowed values: Rent, Sale");
                property.ListingType = request.ListingType;
            }

            // --- replace child collections if JSON provided ---
            if (request.FeaturesJson != null)
            {
                property.PropertyFeatures.Clear();
                var parsed = JsonSerializer.Deserialize<List<PropertyFeatureRequest>>(
                    request.FeaturesJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (parsed != null)
                    foreach (var f in parsed.Where(f => !string.IsNullOrWhiteSpace(f.FeatureName)))
                        property.PropertyFeatures.Add(new PropertyFeatures
                        {
                            FeatureName        = f.FeatureName,
                            FeatureDescription = f.FeatureDescription ?? string.Empty,
                            CreatedAt          = DateTime.UtcNow
                        });
            }

            if (request.AmenityIdsJson != null)
            {
                property.PropertyAmenities.Clear();
                var ids = JsonSerializer.Deserialize<List<int>>(request.AmenityIdsJson);
                if (ids != null)
                    foreach (var id in ids.Where(id => id > 0))
                        property.PropertyAmenities.Add(new PropertyAmenities { AmenityID = id });
            }

            if (request.NearbyPlacesJson != null)
            {
                property.PropertyNearby.Clear();
                var parsed = JsonSerializer.Deserialize<List<PropertyNearbyRequest>>(
                    request.NearbyPlacesJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (parsed != null)
                    foreach (var n in parsed.Where(n => !string.IsNullOrWhiteSpace(n.PlaceName)))
                        property.PropertyNearby.Add(new PropertyNearby
                        {
                            PlaceName = n.PlaceName,
                            PlaceType = n.PlaceType,
                            Distance  = n.Distance,
                            Latitude  = n.Latitude,
                            Longitude = n.Longitude,
                            CreatedAt = DateTime.UtcNow
                        });
            }

            // --- media: remove by IDs ---
            if (!string.IsNullOrWhiteSpace(request.RemoveMediaIdsJson))
            {
                var removeIds = JsonSerializer.Deserialize<List<int>>(request.RemoveMediaIdsJson) ?? new();
                var toRemove  = property.PropertyMedia.Where(m => removeIds.Contains(m.MediaID)).ToList();
                foreach (var m in toRemove)
                    property.PropertyMedia.Remove(m);
            }

            // --- media: promote existing to primary ---
            if (request.NewPrimaryMediaId.HasValue)
            {
                foreach (var m in property.PropertyMedia)
                    m.IsPrimary = m.MediaID == request.NewPrimaryMediaId.Value;
            }

            // --- media: upload new files ---
            if (request.NewMediaFiles != null && request.NewMediaFiles.Count > 0)
            {
                int nextOrder = property.PropertyMedia.Any()
                    ? property.PropertyMedia.Max(m => m.DisplayOrder) + 1
                    : 1;

                for (int i = 0; i < request.NewMediaFiles.Count; i++)
                {
                    var url      = await _cloudinaryService.UploadImageAsync(request.NewMediaFiles[i], "properties/media");
                    var isPrimary = i == request.NewPrimaryMediaIndex;

                    if (isPrimary)
                        foreach (var existing in property.PropertyMedia)
                            existing.IsPrimary = false;

                    property.PropertyMedia.Add(new PropertyMedia
                    {
                        MediaType    = "Image",
                        MediaURL     = url,
                        IsPrimary    = isPrimary,
                        DisplayOrder = nextOrder + i,
                        CreatedAt    = DateTime.UtcNow
                    });
                }
            }

            property.UpdatedAt = DateTime.UtcNow;
            await _propertyRepository.SaveChangesAsync();
        }

        public async Task<PropertySearchResultDto> SearchPropertiesAsync(PropertySearchParams searchParams)
        {
            var pageSize = Math.Clamp(searchParams.PageSize, 1, 50);
            var page     = Math.Max(searchParams.Page, 1);
            searchParams.PageSize = pageSize;
            searchParams.Page     = page;

            var (data, totalCount) = await _propertyRepository.SearchPropertiesAdvancedAsync(searchParams);

            return new PropertySearchResultDto
            {
                TotalCount = totalCount,
                Page       = page,
                PageSize   = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize),
                Data       = data
            };
        }

        public async Task<PropertyInquiryDto> SubmitInquiryAsync(
            int propertyId,
            SubmitPropertyInquiryRequest request)
        {
            var exists = await _propertyRepository.GetPropertyDetailsByIdAsync(propertyId);
            if (exists == null)
                throw new KeyNotFoundException("Property not found");

            var inquiry = new PropertyInquiry
            {
                PropertyID    = propertyId,
                InquirerName  = request.InquirerName,
                InquirerEmail = request.InquirerEmail,
                InquirerPhone = request.InquirerPhone,
                Message       = request.Message,
                Status        = "New",
                CreatedAt     = DateTime.UtcNow
            };

            await _propertyRepository.AddInquiryAsync(inquiry);
            await _propertyRepository.SaveChangesAsync();

            return new PropertyInquiryDto
            {
                InquiryID     = inquiry.InquiryID,
                PropertyID    = inquiry.PropertyID,
                InquirerName  = inquiry.InquirerName,
                InquirerEmail = inquiry.InquirerEmail,
                InquirerPhone = inquiry.InquirerPhone,
                Message       = inquiry.Message,
                Status        = inquiry.Status,
                CreatedAt     = inquiry.CreatedAt
            };
        }
    }
}
