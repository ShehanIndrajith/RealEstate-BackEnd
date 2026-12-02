using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Shared.DTOs.Agent;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Infrastructure.Repositories
{
    public class AgentRepository : IAgentRepository
    {
        private readonly RealEstateDbContext _context;

        public AgentRepository(RealEstateDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Agent agent)
        {
            await _context.Agents.AddAsync(agent);
        }

        public async Task<Agent?> GetByUserIdAsync(int userId)
        {
            return await _context.Agents
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserID == userId);
        }

        public async Task<bool> AgentExistsAsync(int agentId)
        {
            return await _context.Agents.AnyAsync(a => a.AgentID == agentId && a.IsActive && a.User.IsActive);
        }

        public async Task<List<AgentListItemDto>> GetAllAgentsAsync()
        {
            return await _context.Agents
                .AsNoTracking()
                .Where(a => a.IsActive && a.User.IsActive)
                .Select(a => new AgentListItemDto
                {
                    UserID        = a.UserID,
                    AgentID       = a.AgentID,
                    AgentPhoto    = a.User.ProfilePictureURL,
                    AgentName     = a.User.FullName,
                    Designation   = a.NationalRanking,
                    IsVerified    = a.IsVerified,
                    Rating        = _context.AgentReviews
                                        .Where(r => r.AgentID == a.AgentID)
                                        .Average(r => (double?)r.Rating) ?? 0.0,
                    ReviewCount   = _context.AgentReviews.Count(r => r.AgentID == a.AgentID),
                    PropertyCount = _context.Properties.Count(p => p.AgentID == a.AgentID && p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"),
                    Location      = a.Location,
                    ExpertiseTags = a.AgentExpertise.Select(e => e.Name).ToList(),
                    Bio           = a.Bio,
                    PhoneNumber   = a.User.PhoneNumber,
                    Email         = a.User.Email,
                    JoinedAt      = a.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<AgentProfileDto?> GetAgentProfileByIdAsync(int agentId)
        {
            var profile = await _context.Agents
                .AsNoTracking()
                .Where(a => a.AgentID == agentId && a.IsActive && a.User.IsActive)
                .Select(a => new AgentProfileDto
                {
                    AgentID            = a.AgentID,
                    UserID             = a.UserID,
                    FullName           = a.User.FullName,
                    Email              = a.User.Email,
                    PhoneNumber        = a.User.PhoneNumber,
                    WhatsAppNumber     = a.User.WhatsAppNumber,
                    ProfilePictureURL  = a.User.ProfilePictureURL,
                    Bio                = a.Bio,
                    Location           = a.Location,
                    ExperienceYears    = a.ExperienceYears,
                    NationalRanking    = a.NationalRanking,
                    IsVerified         = a.IsVerified,
                    TotalPropertiesListed = a.AgentStats != null ? a.AgentStats.TotalPropertiesListed : 0,
                    TotalSales         = a.AgentStats != null ? a.AgentStats.TotalSales : 0,
                    // Computed from actual reviews so new reviews are reflected immediately
                    // (AgentStats.AvgRating is never updated when a review is submitted)
                    AvgRating          = _context.AgentReviews
                                            .Where(r => r.AgentID == a.AgentID)
                                            .Average(r => (decimal?)r.Rating) ?? 0m,
                    YearsExperience    = a.AgentStats != null ? a.AgentStats.YearsExperience : 0,
                    ReviewCount        = _context.AgentReviews.Count(r => r.AgentID == a.AgentID),
                    ExpertiseTags      = a.AgentExpertise.Select(e => e.Name).ToList(),
                    Properties = _context.Properties
                        .Where(p => p.AgentID == a.AgentID && p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment")
                        .OrderByDescending(p => p.IsFeatured)
                        .ThenByDescending(p => p.CreatedAt)
                        .Select(p => new PropertyCardDto
                        {
                            Id       = p.PropertyID,
                            Image    = p.PropertyMedia
                                           .OrderByDescending(m => m.IsPrimary)
                                           .ThenBy(m => m.DisplayOrder)
                                           .Select(m => m.MediaURL)
                                           .FirstOrDefault(),
                            Price    = p.Price,
                            Title    = p.Title,
                            Location = p.City + (p.State != null ? ", " + p.State : ""),
                            Bedrooms = p.Bedrooms,
                            Bathrooms = p.Bathrooms,
                            Area     = p.AreaSqFt,
                            Type     = p.PropertyType,
                            ListingType = p.ListingType,
                            IsVerified  = p.IsVerified,
                            IsFeatured  = p.IsFeatured
                        })
                        .ToList(),
                    Reviews = _context.AgentReviews
                        .Where(r => r.AgentID == a.AgentID)
                        .OrderByDescending(r => r.CreatedAt)
                        .Take(5)
                        .Select(r => new AgentReviewDto
                        {
                            ReviewID     = r.ReviewID,
                            ReviewerName = r.ReviewerName,
                            ReviewerImage = r.ReviewerImage,
                            Rating       = r.Rating,
                            Comment      = r.Comment,
                            HelpfulCount = r.HelpfulCount,
                            ReviewDate   = r.ReviewDate,
                            CreatedAt    = r.CreatedAt
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            return profile;
        }

        public async Task<List<AgentReviewDto>> GetAgentReviewsAsync(int agentId)
        {
            return await _context.AgentReviews
                .AsNoTracking()
                .Where(r => r.AgentID == agentId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new AgentReviewDto
                {
                    ReviewID      = r.ReviewID,
                    ReviewerName  = r.ReviewerName,
                    ReviewerImage = r.ReviewerImage,
                    Rating        = r.Rating,
                    Comment       = r.Comment,
                    HelpfulCount  = r.HelpfulCount,
                    ReviewDate    = r.ReviewDate,
                    CreatedAt     = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> HasUserReviewedAgentAsync(int agentId, int reviewerId)
        {
            return await _context.AgentReviews
                .AnyAsync(r => r.AgentID == agentId && r.ReviewerID == reviewerId);
        }

        public async Task AddReviewAsync(AgentReview review)
        {
            await _context.AgentReviews.AddAsync(review);
        }

        public async Task AddAgentExpertisesIfNotExistsAsync(int agentId, List<string> expertises)
        {
            var existing = await _context.AgentExpertise
                .Where(e => e.AgentID == agentId)
                .Select(e => e.Name)
                .ToListAsync();

            var newEntries = expertises
                .Where(e => !existing.Contains(e))
                .Select(e => new AgentExpertise
                {
                    AgentID   = agentId,
                    Name      = e,
                    CreatedAt = DateTime.UtcNow
                })
                .ToList();

            if (newEntries.Any())
            {
                await _context.AgentExpertise.AddRangeAsync(newEntries);
                await _context.SaveChangesAsync();
            }
        }

        public async Task SyncAgentExpertisesAsync(int agentId, List<string> expertises)
        {
            var wanted = expertises
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var existing = await _context.AgentExpertise
                .Where(e => e.AgentID == agentId)
                .ToListAsync();

            var toRemove = existing
                .Where(e => !wanted.Contains(e.Name, StringComparer.OrdinalIgnoreCase))
                .ToList();

            var toAdd = wanted
                .Where(w => !existing.Any(e => string.Equals(e.Name, w, StringComparison.OrdinalIgnoreCase)))
                .Select(w => new AgentExpertise
                {
                    AgentID   = agentId,
                    Name      = w,
                    CreatedAt = DateTime.UtcNow
                })
                .ToList();

            if (toRemove.Count > 0) _context.AgentExpertise.RemoveRange(toRemove);
            if (toAdd.Count > 0) await _context.AgentExpertise.AddRangeAsync(toAdd);

            if (toRemove.Count > 0 || toAdd.Count > 0)
                await _context.SaveChangesAsync();
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<AgentDashboardDto?> GetAgentDashboardAsync(int agentId)
        {
            var agent = await _context.Agents
                .AsNoTracking()
                .Where(a => a.AgentID == agentId)
                .Select(a => new
                {
                    a.AgentID,
                    FullName = a.User.FullName,
                    a.User.ProfilePictureURL,
                    a.IsVerified,
                    TotalSales = a.AgentStats != null ? a.AgentStats.TotalSales : 0,
                    AvgRating  = _context.AgentReviews
                                    .Where(r => r.AgentID == a.AgentID)
                                    .Average(r => (decimal?)r.Rating) ?? 0m
                })
                .FirstOrDefaultAsync();

            if (agent == null)
                return null;

            var propertyCounts = await _context.Properties
                .Where(p => p.AgentID == agentId)
                .GroupBy(p => 1)
                .Select(g => new
                {
                    Total    = g.Count(),
                    // Active = live & approved; Pending = live but awaiting admin approval
                    Active   = g.Count(p => p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && p.Status != "Pending" && p.Status != "AwaitingPayment"),
                    Pending  = g.Count(p => p.IsActive && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow) && (p.Status == "Pending" || p.Status == "AwaitingPayment")),   // not published yet
                    Inactive = g.Count(p => !p.IsActive || (p.ExpiredAt != null && p.ExpiredAt <= DateTime.UtcNow))
                })
                .FirstOrDefaultAsync();

            var reviewCount = await _context.AgentReviews.CountAsync(r => r.AgentID == agentId);

            var propertyIds = _context.Properties.Where(p => p.AgentID == agentId).Select(p => p.PropertyID);

            var totalInquiries = await _context.PropertyInquiries.CountAsync(i => propertyIds.Contains(i.PropertyID));
            var newInquiries   = await _context.PropertyInquiries.CountAsync(i => propertyIds.Contains(i.PropertyID) && i.Status == "New");

            var recentProperties = await _context.Properties
                .AsNoTracking()
                .Where(p => p.AgentID == agentId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new PropertyListItemDto
                {
                    PropertyID    = p.PropertyID,
                    AgentID       = p.AgentID,
                    Title         = p.Title,
                    PropertyType  = p.PropertyType,
                    Status        = p.Status,
                    ListingType   = p.ListingType,
                    Price         = p.Price,
                    AreaSqFt      = p.AreaSqFt,
                    Bedrooms      = p.Bedrooms,
                    Bathrooms     = p.Bathrooms,
                    Parking       = p.Parking,
                    Description   = p.Description,
                    AddressLine1  = p.AddressLine1,
                    AddressLine2  = p.AddressLine2,
                    City          = p.City,
                    State         = p.State,
                    Country       = p.Country,
                    ZipCode       = p.ZipCode,
                    IsFeatured    = p.IsFeatured,
                    PricePerSqFt  = p.PricePerSqFt,
                    YearBuilt     = p.YearBuilt,
                    IsVerified    = p.IsVerified,
                    IsActive      = p.IsActive,
                    CreatedAt     = p.CreatedAt,
                    UpdatedAt     = p.UpdatedAt,
                    ExpiredAt     = p.ExpiredAt
                })
                .ToListAsync();

            var recentInquiries = await _context.PropertyInquiries
                .AsNoTracking()
                .Where(i => propertyIds.Contains(i.PropertyID))
                .OrderByDescending(i => i.CreatedAt)
                .Take(5)
                .Select(i => new AgentInquiryDto
                {
                    InquiryID     = i.InquiryID,
                    PropertyID    = i.PropertyID,
                    PropertyTitle = i.Property.Title,
                    InquirerName  = i.InquirerName,
                    InquirerEmail = i.InquirerEmail,
                    InquirerPhone = i.InquirerPhone,
                    Message       = i.Message,
                    Status        = i.Status,
                    CreatedAt     = i.CreatedAt
                })
                .ToListAsync();

            return new AgentDashboardDto
            {
                AgentID            = agent.AgentID,
                FullName           = agent.FullName,
                ProfilePictureURL  = agent.ProfilePictureURL,
                IsVerified         = agent.IsVerified,
                TotalProperties    = propertyCounts?.Total ?? 0,
                ActiveProperties   = propertyCounts?.Active ?? 0,
                PendingProperties  = propertyCounts?.Pending ?? 0,
                InactiveProperties = propertyCounts?.Inactive ?? 0,
                TotalSales         = agent.TotalSales,
                AvgRating          = agent.AvgRating,
                ReviewCount        = reviewCount,
                TotalInquiries     = totalInquiries,
                NewInquiries       = newInquiries,
                RecentProperties   = recentProperties,
                RecentInquiries    = recentInquiries
            };
        }

        public async Task<List<PropertyListItemDto>> GetPropertiesByAgentIdAsync(int agentId)
        {
            return await _context.Properties
                .AsNoTracking()
                .Where(p => p.AgentID == agentId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PropertyListItemDto
                {
                    PropertyID    = p.PropertyID,
                    AgentID       = p.AgentID,
                    Title         = p.Title,
                    PropertyType  = p.PropertyType,
                    Status        = p.Status,
                    ListingType   = p.ListingType,
                    Price         = p.Price,
                    AreaSqFt      = p.AreaSqFt,
                    Bedrooms      = p.Bedrooms,
                    Bathrooms     = p.Bathrooms,
                    Parking       = p.Parking,
                    Description   = p.Description,
                    AddressLine1  = p.AddressLine1,
                    AddressLine2  = p.AddressLine2,
                    City          = p.City,
                    State         = p.State,
                    Country       = p.Country,
                    ZipCode       = p.ZipCode,
                    IsFeatured    = p.IsFeatured,
                    PricePerSqFt  = p.PricePerSqFt,
                    YearBuilt     = p.YearBuilt,
                    IsVerified    = p.IsVerified,
                    IsActive      = p.IsActive,
                    CreatedAt     = p.CreatedAt,
                    UpdatedAt     = p.UpdatedAt,
                    ExpiredAt     = p.ExpiredAt
                })
                .ToListAsync();
        }

        public async Task<List<AgentInquiryDto>> GetInquiriesByAgentIdAsync(int agentId)
        {
            return await _context.PropertyInquiries
                .AsNoTracking()
                .Where(i => i.Property.AgentID == agentId)
                .OrderByDescending(i => i.CreatedAt)
                .Select(i => new AgentInquiryDto
                {
                    InquiryID     = i.InquiryID,
                    PropertyID    = i.PropertyID,
                    PropertyTitle = i.Property.Title,
                    InquirerName  = i.InquirerName,
                    InquirerEmail = i.InquirerEmail,
                    InquirerPhone = i.InquirerPhone,
                    Message       = i.Message,
                    Status        = i.Status,
                    CreatedAt     = i.CreatedAt
                })
                .ToListAsync();
        }
    }
}
