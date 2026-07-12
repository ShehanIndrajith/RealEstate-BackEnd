using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Interfaces;
using RealEstate.Shared.DTOs.Admin;

namespace RealEstate.Infrastructure.Repositories
{
    public class AdminRepository : IAdminRepository
    {
        private readonly RealEstateDbContext _context;

        public AdminRepository(RealEstateDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardStatsDto> GetDashboardStatsAsync()
        {
            var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var totalProperties = await _context.Properties.CountAsync();
            var newProperties = await _context.Properties.CountAsync(p => p.CreatedAt >= monthStart);

            var totalAgents = await _context.Agents.CountAsync(a => a.IsActive);
            var newAgents = await _context.Agents.CountAsync(a => a.IsActive && a.CreatedAt >= monthStart);

            var totalBuilders = await _context.Builders.CountAsync(b => b.IsActive);
            var newBuilders = await _context.Builders.CountAsync(b => b.IsActive && b.CreatedAt >= monthStart);

            var totalUsers = await _context.Users.CountAsync();
            var newUsers = await _context.Users.CountAsync(u => u.CreatedAt >= monthStart);

            var pendingProperties = await _context.Properties.CountAsync(p => p.IsActive && p.Status == "Pending");
            var unverifiedAgents = await _context.Agents.CountAsync(a => a.IsActive && !a.IsVerified);
            var unverifiedBuilders = await _context.Builders.CountAsync(b => b.IsActive && !b.IsVerified);

            var recentProperties = await _context.Properties
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new AdminPropertyListItemDto
                {
                    PropertyID = p.PropertyID,
                    Title = p.Title,
                    PropertyType = p.PropertyType,
                    City = p.City,
                    Price = p.Price,
                    ListingType = p.ListingType,
                    AgentID = p.AgentID,
                    AgentName = p.Agent != null ? p.Agent.User.FullName : null,
                    Status = !p.IsActive ? "rejected" : (p.Status == "Pending" ? "pending" : "active"),
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            var recentAgents = await _context.Agents
                .AsNoTracking()
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .Select(a => new AdminAgentSummaryDto
                {
                    AgentID = a.AgentID,
                    FullName = a.User.FullName,
                    Email = a.User.Email,
                    IsVerified = a.IsVerified,
                    PropertyCount = _context.Properties.Count(p => p.AgentID == a.AgentID && p.IsActive)
                })
                .ToListAsync();

            var recentBuilders = await _context.Builders
                .AsNoTracking()
                .Where(b => b.IsActive)
                .OrderByDescending(b => b.CreatedAt)
                .Take(5)
                .Select(b => new AdminBuilderSummaryDto
                {
                    BuilderID = b.BuilderID,
                    CompanyName = b.CompanyName ?? b.User.FullName,
                    Location = b.Location,
                    IsVerified = b.IsVerified,
                    ProjectCount = b.BuilderStats != null ? b.BuilderStats.TotalProjects : 0
                })
                .ToListAsync();

            return new DashboardStatsDto
            {
                TotalProperties = totalProperties,
                NewPropertiesThisMonth = newProperties,
                TotalAgents = totalAgents,
                NewAgentsThisMonth = newAgents,
                TotalBuilders = totalBuilders,
                NewBuildersThisMonth = newBuilders,
                TotalUsers = totalUsers,
                NewUsersThisMonth = newUsers,
                PendingPropertiesCount = pendingProperties,
                UnverifiedAgentsCount = unverifiedAgents,
                UnverifiedBuildersCount = unverifiedBuilders,
                RecentProperties = recentProperties,
                RecentAgents = recentAgents,
                RecentBuilders = recentBuilders
            };
        }

        public async Task<List<AdminPropertyListItemDto>> GetAllPropertiesAsync()
        {
            return await _context.Properties
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new AdminPropertyListItemDto
                {
                    PropertyID = p.PropertyID,
                    Title = p.Title,
                    PropertyType = p.PropertyType,
                    City = p.City,
                    Price = p.Price,
                    ListingType = p.ListingType,
                    AgentID = p.AgentID,
                    AgentName = p.Agent != null ? p.Agent.User.FullName : null,
                    Status = !p.IsActive ? "rejected" : (p.Status == "Pending" ? "pending" : "active"),
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> ApprovePropertyAsync(int propertyId)
        {
            var property = await _context.Properties.FirstOrDefaultAsync(p => p.PropertyID == propertyId);
            if (property == null) return false;

            property.Status = "Approved";
            property.IsVerified = true;
            property.IsActive = true;
            property.ExpiredAt = null;
            property.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RejectPropertyAsync(int propertyId)
        {
            var property = await _context.Properties.FirstOrDefaultAsync(p => p.PropertyID == propertyId);
            if (property == null) return false;

            property.IsActive = false;
            property.IsVerified = false;
            property.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeletePropertyAsync(int propertyId)
        {
            var property = await _context.Properties.FirstOrDefaultAsync(p => p.PropertyID == propertyId);
            if (property == null) return false;

            _context.Properties.Remove(property);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetAgentVerifiedAsync(int agentId, bool isVerified)
        {
            var agent = await _context.Agents.FirstOrDefaultAsync(a => a.AgentID == agentId);
            if (agent == null) return false;

            agent.IsVerified = isVerified;
            agent.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetBuilderVerifiedAsync(int builderId, bool isVerified)
        {
            var builder = await _context.Builders.FirstOrDefaultAsync(b => b.BuilderID == builderId);
            if (builder == null) return false;

            builder.IsVerified = isVerified;
            builder.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<AdminReviewListItemDto>> GetAllReviewsAsync()
        {
            var agentReviews = _context.AgentReviews
                .AsNoTracking()
                .Select(r => new AdminReviewListItemDto
                {
                    ReviewID = r.ReviewID,
                    TargetType = "Agent",
                    TargetID = r.AgentID,
                    TargetName = r.Agent != null ? r.Agent.User.FullName : "Unknown",
                    ReviewerName = r.ReviewerName,
                    ReviewerEmail = r.Reviewer != null ? r.Reviewer.Email : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                });

            var builderReviews = _context.BuilderReviews
                .AsNoTracking()
                .Select(r => new AdminReviewListItemDto
                {
                    ReviewID = r.ReviewID,
                    TargetType = "Builder",
                    TargetID = r.BuilderID,
                    TargetName = r.Builder != null ? (r.Builder.CompanyName ?? r.Builder.User.FullName) : "Unknown",
                    ReviewerName = r.ReviewerName,
                    ReviewerEmail = r.ReviewerEmail,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                });

            return await agentReviews
                .Concat(builderReviews)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> DeleteAgentReviewAsync(int reviewId)
        {
            var review = await _context.AgentReviews.FirstOrDefaultAsync(r => r.ReviewID == reviewId);
            if (review == null) return false;

            _context.AgentReviews.Remove(review);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteBuilderReviewAsync(int reviewId)
        {
            var review = await _context.BuilderReviews.FirstOrDefaultAsync(r => r.ReviewID == reviewId);
            if (review == null) return false;

            _context.BuilderReviews.Remove(review);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<AdminUserListItemDto>> GetAllUsersAsync()
        {
            return await _context.Users
                .AsNoTracking()
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new AdminUserListItemDto
                {
                    UserID = u.UserID,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> SetUserActiveAsync(int userId, bool isActive)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == userId);
            if (user == null || user.Role == "Admin") return false;

            user.IsActive = isActive;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == userId);
            if (user == null || user.Role == "Admin") return false;

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
