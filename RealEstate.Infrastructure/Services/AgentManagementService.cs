using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Agent;
using RealEstate.Shared.DTOs.Common;

namespace RealEstate.Infrastructure.Services
{
    public class AgentManagementService : IAgentManagementService
    {
        private readonly RealEstateDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public AgentManagementService(RealEstateDbContext context, ICloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        private async Task<int> GetAgentIdAsync(int userId)
        {
            var agentId = await _context.Agents
                .Where(a => a.UserID == userId)
                .Select(a => (int?)a.AgentID)
                .FirstOrDefaultAsync();
            return agentId ?? throw new KeyNotFoundException("Agent profile not found for this user");
        }

        public async Task<AgentPropertyEditDto> GetMyPropertyForEditAsync(int userId, int propertyId)
        {
            var agentId = await GetAgentIdAsync(userId);

            var dto = await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyID == propertyId && p.AgentID == agentId)
                .Select(p => new AgentPropertyEditDto
                {
                    PropertyID   = p.PropertyID,
                    Title        = p.Title,
                    PropertyType = p.PropertyType,
                    ListingType  = p.ListingType,
                    Status       = p.Status,
                    IsActive     = p.IsActive,
                    ExpiredAt    = p.ExpiredAt,
                    Price        = p.Price,
                    AreaSqFt     = p.AreaSqFt,
                    Bedrooms     = p.Bedrooms,
                    Bathrooms    = p.Bathrooms,
                    Parking      = p.Parking,
                    YearBuilt    = p.YearBuilt,
                    PricePerSqFt = p.PricePerSqFt,
                    Description  = p.Description,
                    AddressLine1 = p.AddressLine1,
                    AddressLine2 = p.AddressLine2,
                    City         = p.City,
                    State        = p.State,
                    Country      = p.Country,
                    ZipCode      = p.ZipCode,
                    IsFeatured   = p.IsFeatured,
                    Features = p.PropertyFeatures
                        .OrderBy(f => f.FeatureID)
                        .Select(f => new AgentPropertyFeatureDto
                        {
                            FeatureName        = f.FeatureName,
                            FeatureDescription = f.FeatureDescription
                        }).ToList(),
                    AmenityIds = p.PropertyAmenities.Select(a => a.AmenityID).ToList(),
                    NearbyPlaces = p.PropertyNearby
                        .OrderBy(n => n.NearbyID)
                        .Select(n => new AgentPropertyNearbyDto
                        {
                            PlaceName = n.PlaceName,
                            PlaceType = n.PlaceType,
                            Distance  = n.Distance
                        }).ToList(),
                    Media = p.PropertyMedia
                        .OrderByDescending(m => m.IsPrimary)
                        .ThenBy(m => m.DisplayOrder)
                        .Select(m => new AgentPropertyMediaDto
                        {
                            MediaID      = m.MediaID,
                            MediaURL     = m.MediaURL,
                            MediaType    = m.MediaType,
                            IsPrimary    = m.IsPrimary,
                            DisplayOrder = m.DisplayOrder
                        }).ToList()
                })
                .AsSplitQuery()
                .FirstOrDefaultAsync();

            return dto ?? throw new KeyNotFoundException("Property not found");
        }

        public async Task<AgentInquiryDto> UpdateInquiryStatusAsync(int userId, int inquiryId, string status)
        {
            var normalized = InquiryStatuses.Normalize(status)
                ?? throw new ArgumentException($"Invalid status. Allowed values: {string.Join(", ", InquiryStatuses.All)}");

            var agentId = await GetAgentIdAsync(userId);

            var inquiry = await _context.PropertyInquiries
                .Include(i => i.Property)
                .FirstOrDefaultAsync(i => i.InquiryID == inquiryId && i.Property.AgentID == agentId)
                ?? throw new KeyNotFoundException("Inquiry not found");

            inquiry.Status = normalized;
            if (normalized == InquiryStatuses.Responded)
                inquiry.ResponseAt ??= DateTime.UtcNow;
            else
                inquiry.ResponseAt = null;

            await _context.SaveChangesAsync();

            return new AgentInquiryDto
            {
                InquiryID     = inquiry.InquiryID,
                PropertyID    = inquiry.PropertyID,
                PropertyTitle = inquiry.Property.Title,
                InquirerName  = inquiry.InquirerName,
                InquirerEmail = inquiry.InquirerEmail,
                InquirerPhone = inquiry.InquirerPhone ?? string.Empty,
                Message       = inquiry.Message ?? string.Empty,
                Status        = inquiry.Status,
                CreatedAt     = inquiry.CreatedAt
            };
        }

        public async Task<string> UploadProfilePhotoAsync(int userId, IFormFile file)
        {
            ImageUploadRules.Validate(file);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == userId && u.IsActive)
                ?? throw new KeyNotFoundException("User not found");

            var url = await _cloudinaryService.UploadImageAsync(file, $"users/{userId}/profile");

            user.ProfilePictureURL = url;   // Users.ProfilePictureURL is varchar(255)
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return url;
        }
    }

    internal static class ImageUploadRules
    {
        public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

        public static void Validate(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Please choose an image to upload");
            if (file.Length > MaxBytes)
                throw new ArgumentException("Image must be 5 MB or smaller");
            if (string.IsNullOrEmpty(file.ContentType) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Only image files are allowed");
        }
    }
}
