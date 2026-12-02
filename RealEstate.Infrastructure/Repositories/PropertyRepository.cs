using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Shared.DTOs.Property;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Infrastructure.Repositories
{
    public class PropertyRepository : IPropertyRepository
    {
        private readonly RealEstateDbContext _context;

        public PropertyRepository(RealEstateDbContext context)
        {
            _context = context;
        }

        public async Task<List<Property>> GetAllPropertiesAsync()
        {
            return await _context.Properties
        .Include(p => p.Agent)
        .Include(p => p.PropertyMedia)
        .Include(p => p.PropertyFeatures)
        .Include(p => p.PropertyAmenities)
        .Include(p => p.PropertyNearby)
        .Include(p => p.PropertyInquiries)
        .ToListAsync();
        }


        public async Task<List<PropertyCardDto>> GetAllActivePropertiesAsync()
        {
            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"
                            && p.Agent.IsActive && p.Agent.User.IsActive)   // hide listings of deactivated accounts
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PropertyCardDto
                {
                    Id = p.PropertyID,
                    Image = p.PropertyMedia
                        .OrderByDescending(m => m.IsPrimary)
                        .ThenBy(m => m.DisplayOrder)
                        .Select(m => m.MediaURL)
                        .FirstOrDefault(),

                    Price = p.Price,
                    Title = p.Title,
                    Location = (p.City ?? "")
                               + (p.State != null && p.State != "" ? ", " + p.State : ""),
                    Bedrooms = p.Bedrooms,
                    Bathrooms = p.Bathrooms,
                    Area = p.AreaSqFt,
                    Type = p.PropertyType,
                    ListingType = p.ListingType,
                    IsVerified = p.IsVerified,
                    IsFeatured = p.IsFeatured,
                    Parking = p.Parking,
                    YearBuilt = p.YearBuilt,
                    CreatedAt = p.CreatedAt,
                    AmenityIds = p.PropertyAmenities.Select(a => a.AmenityID).ToList()
                })
                .AsSplitQuery()
                .ToListAsync();
        }

        public async Task<List<PropertyCardDto>> GetAllFeaturedPropertiesAsync()
        {
            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.IsFeatured && p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"
                            && p.Agent.IsActive && p.Agent.User.IsActive)   // hide listings of deactivated accounts
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PropertyCardDto
                {
                    Id = p.PropertyID,
                    Image = p.PropertyMedia
                        .OrderByDescending(m => m.IsPrimary)
                        .ThenBy(m => m.DisplayOrder)
                        .Select(m => m.MediaURL)
                        .FirstOrDefault(),

                    Price = p.Price,
                    Title = p.Title,
                    Location = (p.City ?? "")
                               + (p.State != null && p.State != "" ? ", " + p.State : ""),
                    Bedrooms = p.Bedrooms,
                    Bathrooms = p.Bathrooms,
                    Area = p.AreaSqFt,
                    Type = p.PropertyType,
                    ListingType = p.ListingType,
                    IsVerified = p.IsVerified,
                    IsFeatured = p.IsFeatured
                })
                .ToListAsync();
        }



        public async Task<List<Property>> SearchPropertiesAsync(string? propertyType,string? listingType, string? city, int? agentId)
        {
            // Only live, approved listings are public
            IQueryable<Property> q = _context.Properties
                .AsNoTracking()
                .Where(p => p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"
                            && p.Agent.IsActive && p.Agent.User.IsActive);  // hide listings of deactivated accounts;

            if (!string.IsNullOrWhiteSpace(propertyType))
                q = q.Where(p => p.PropertyType == propertyType);

            if (!string.IsNullOrWhiteSpace(listingType))
                q = q.Where(p => p.ListingType == listingType);

            if (!string.IsNullOrWhiteSpace(city))
                q = q.Where(p => p.City == city);

            if (agentId > 0)
                q = q.Where(p => p.AgentID == agentId);

            q = q.Include(p => p.Agent).ThenInclude(a => a.AgentStats)
                 .Include(p => p.Agent).ThenInclude(a => a.AgentExpertise)
                 .Include(p => p.PropertyMedia)
                 .AsSplitQuery()
                 .OrderByDescending(p => p.CreatedAt);

            return await q.ToListAsync();
        }

        //public async Task<Property?> GetPropertyDetailsByIdAsync(int propertyId)
        //{
        //    return await _context.Properties
        //        .AsNoTracking()
        //        .Where(p => p.PropertyID == propertyId)
        //        .Include(p => p.Agent)
        //        .Include(p => p.PropertyMedia)
        //        .Include(p => p.PropertyFeatures)
        //        .Include(p => p.PropertyAmenities)
        //        .Include(p => p.PropertyNearby)
        //        .Include(p => p.PropertyInquiries)
        //        .FirstOrDefaultAsync();
        //}

        public async Task<List<string>> GetTopCitiesAsync(int count)
        {
            if (count <= 0) return new List<string>();

            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.City != null && p.City.Trim() != "" && p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"
                            && p.Agent.IsActive && p.Agent.User.IsActive)   // hide listings of deactivated accounts
                .GroupBy(p => p.City.Trim())
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .Take(count)
                .Select(g => g.Key)
                .ToListAsync();
        }

        public async Task<int> AddPropertyAsync(Property property)
        {
            await _context.Properties.AddAsync(property);
            await _context.SaveChangesAsync();
            return property.PropertyID;
        }

        public async Task UpdateAsync(Property property)
        {
            _context.Properties.Update(property);
            await _context.SaveChangesAsync();
        }

        public async Task<List<PropertyMedia>> GetAllMediaByPropertyIdAsync(int propertyId)
        {
            return await _context.PropertyMedia
                .AsNoTracking()
                .Where(m => m.PropertyID == propertyId)
                .OrderByDescending(m => m.IsPrimary)   // primary first
                .ThenBy(m => m.DisplayOrder)           // then display order
                .ThenBy(m => m.MediaID)                // stable ordering
                .ToListAsync();
        }

        public async Task<PropertyDetailsDto?> GetPropertyDetailsByIdAsync(int propertyId)
        {
            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyID == propertyId && p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"
                            && p.Agent.IsActive && p.Agent.User.IsActive)   // hide listings of deactivated accounts
                .Select(p => new PropertyDetailsDto
                {
                    PropertyId = p.PropertyID,
                    AgentID = p.AgentID,
                    Description = p.Description,

                    Title = p.Title,
                    Price = p.Price,

                    Location = (p.City ?? "")
                               + (!string.IsNullOrWhiteSpace(p.State) ? ", " + p.State : ""),

                    ListingType = p.ListingType,

                    Bedrooms = p.Bedrooms,
                    Bathrooms = p.Bathrooms,
                    Area = p.AreaSqFt,
                    Parking = p.Parking,
                    PropertyType = p.PropertyType,
                    YearBuilt = p.YearBuilt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<PropertyDescriptionDto?> GetPropertyDescriptionWithFeaturesAsync(int propertyId)
        {
            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyID == propertyId)
                .Select(p => new PropertyDescriptionDto
                {
                    PropertyId = p.PropertyID,
                    Description = p.Description,

                    Features = p.PropertyFeatures
                        .OrderBy(f => f.FeatureID)
                        .Select(f => new PropertyFeatureDto
                        {
                            FeatureId = f.FeatureID,
                            FeatureName = f.FeatureName,
                            FeatureDescription = f.FeatureDescription
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<int>> GetAmenityIdsByPropertyIdAsync(int propertyId)
        {
            return await _context.PropertyAmenities
                .AsNoTracking()
                .Where(pa => pa.PropertyID == propertyId)
                .OrderBy(pa => pa.AmenityID)
                .Select(pa => pa.AmenityID)
                .ToListAsync();
        }

        public async Task<List<PropertyNearbyDto>> GetNearbyPlacesByPropertyIdAsync(int propertyId)
        {
            return await _context.PropertyNearby
                .AsNoTracking()
                .Where(n => n.PropertyID == propertyId)
                .OrderBy(n => n.NearbyID)
                .Select(n => new PropertyNearbyDto
                {
                    NearbyID = n.NearbyID,
                    PlaceName = n.PlaceName,
                    PlaceType = n.PlaceType,
                    Distance = n.Distance,
                    Latitude = n.Latitude,
                    Longitude = n.Longitude
                })
                .ToListAsync();
        }

        // Tracked (no AsNoTracking) so the service can mutate child collections
        public async Task<Property?> GetPropertyForUpdateAsync(int propertyId)
        {
            return await _context.Properties
                .Include(p => p.PropertyMedia)
                .Include(p => p.PropertyFeatures)
                .Include(p => p.PropertyAmenities)
                .Include(p => p.PropertyNearby)
                .FirstOrDefaultAsync(p => p.PropertyID == propertyId);
        }

        public async Task<(List<PropertyCardDto> Data, int TotalCount)> SearchPropertiesAdvancedAsync(
            PropertySearchParams p)
        {
            IQueryable<Property> q = _context.Properties
                .AsNoTracking()
                .Where(x => x.IsActive && (x.ExpiredAt == null || x.ExpiredAt > DateTime.UtcNow) && x.Status != "Pending" && x.Status != "AwaitingPayment"
                            && x.Agent.IsActive && x.Agent.User.IsActive);

            if (!string.IsNullOrWhiteSpace(p.PropertyType))
                q = q.Where(x => x.PropertyType == p.PropertyType);

            if (!string.IsNullOrWhiteSpace(p.ListingType))
                q = q.Where(x => x.ListingType == p.ListingType);

            if (!string.IsNullOrWhiteSpace(p.City))
                q = q.Where(x => x.City.Contains(p.City));

            if (p.MinPrice.HasValue)
                q = q.Where(x => x.Price >= p.MinPrice.Value);

            if (p.MaxPrice.HasValue)
                q = q.Where(x => x.Price <= p.MaxPrice.Value);

            if (p.Bedrooms.HasValue)
                q = q.Where(x => x.Bedrooms >= p.Bedrooms.Value);

            if (p.Bathrooms.HasValue)
                q = q.Where(x => x.Bathrooms >= p.Bathrooms.Value);

            if (p.MinArea.HasValue)
                q = q.Where(x => x.AreaSqFt >= p.MinArea.Value);

            if (p.MaxArea.HasValue)
                q = q.Where(x => x.AreaSqFt <= p.MaxArea.Value);

            if (p.IsFeatured.HasValue)
                q = q.Where(x => x.IsFeatured == p.IsFeatured.Value);

            q = p.SortBy switch
            {
                "price-asc"  => q.OrderBy(x => x.Price),
                "price-desc" => q.OrderByDescending(x => x.Price),
                "oldest"     => q.OrderBy(x => x.CreatedAt).ThenBy(x => x.PropertyID),
                _            => q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.PropertyID)
            };

            var totalCount = await q.CountAsync();

            var pageSize = Math.Clamp(p.PageSize, 1, 50);
            var page     = Math.Max(p.Page, 1);

            var data = await q
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PropertyCardDto
                {
                    Id        = x.PropertyID,
                    Image     = x.PropertyMedia
                                    .OrderByDescending(m => m.IsPrimary)
                                    .ThenBy(m => m.DisplayOrder)
                                    .Select(m => m.MediaURL)
                                    .FirstOrDefault(),
                    Price     = x.Price,
                    Title     = x.Title,
                    Location  = (x.City ?? "") + (!string.IsNullOrWhiteSpace(x.State) ? ", " + x.State : ""),
                    Bedrooms  = x.Bedrooms,
                    Bathrooms = x.Bathrooms,
                    Area      = x.AreaSqFt,
                    Type      = x.PropertyType,
                    ListingType = x.ListingType,
                    IsVerified  = x.IsVerified,
                    IsFeatured  = x.IsFeatured
                })
                .ToListAsync();

            return (data, totalCount);
        }

        public async Task AddInquiryAsync(PropertyInquiry inquiry)
        {
            await _context.PropertyInquiries.AddAsync(inquiry);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
