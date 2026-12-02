using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Shared.DTOs.Builder;

namespace RealEstate.Infrastructure.Repositories
{
    public class BuilderRepository : IBuilderRepository
    {
        private readonly RealEstateDbContext _context;

        public BuilderRepository(RealEstateDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Builder builder)
        {
            await _context.Builders.AddAsync(builder);
        }

        public async Task<Builder?> GetByUserIdAsync(int userId)
        {
            return await _context.Builders
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.UserID == userId);
        }

        public async Task<int> AddProjectAsync(BuilderProject project)
        {
            await _context.BuilderProjects.AddAsync(project);
            await _context.SaveChangesAsync();
            return project.ProjectID;
        }

        public async Task<List<BuilderListItemDto>> GetAllBuildersAsync()
        {
            return await _context.Builders
                .AsNoTracking()
                .Where(b => b.IsActive && b.User.IsActive)
                .Select(b => new BuilderListItemDto
                {
                    BuilderID      = b.BuilderID,
                    UserID         = b.UserID,
                    CompanyName    = b.CompanyName ?? b.User.FullName,
                    Description    = b.Description,
                    Location       = b.Location,
                    LogoURL        = b.LogoURL ?? b.User.ProfilePictureURL,
                    IsVerified     = b.IsVerified,
                    EstablishedYear = b.EstablishedYear,
                    ContactEmail   = b.ContactEmail ?? b.User.Email,
                    ContactPhone   = b.ContactPhone ?? b.User.PhoneNumber,
                    WebsiteURL     = b.WebsiteURL,
                    TotalProjects  = b.BuilderStats != null ? b.BuilderStats.TotalProjects : 0,
                    CompletedProjects = b.BuilderStats != null ? b.BuilderStats.Completed : 0,
                    OngoingProjects   = b.BuilderStats != null ? b.BuilderStats.Ongoing : 0,
                    AvgRating      = _context.BuilderReviews
                                        .Where(r => r.BuilderID == b.BuilderID)
                                        .Average(r => (double?)r.Rating) ?? 0.0,
                    ReviewCount    = _context.BuilderReviews.Count(r => r.BuilderID == b.BuilderID),
                    Specialties    = b.BuilderSpecialties
                                        .Select(bs => bs.Specialty.Name)
                                        .ToList(),
                    JoinedAt       = b.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<BuilderProfileDto?> GetBuilderProfileByIdAsync(int builderId)
        {
            return await _context.Builders
                .AsNoTracking()
                .Where(b => b.BuilderID == builderId && b.IsActive && b.User.IsActive)
                .Select(b => new BuilderProfileDto
                {
                    BuilderID       = b.BuilderID,
                    UserID          = b.UserID,
                    CompanyName     = b.CompanyName ?? b.User.FullName,
                    Description     = b.Description,
                    Location        = b.Location,
                    Address         = b.Address,
                    LogoURL         = b.LogoURL ?? b.User.ProfilePictureURL,
                    IsVerified      = b.IsVerified,
                    EstablishedYear = b.EstablishedYear,
                    ContactEmail    = b.ContactEmail ?? b.User.Email,
                    ContactPhone    = b.ContactPhone ?? b.User.PhoneNumber,
                    WebsiteURL      = b.WebsiteURL,
                    Latitude        = b.Latitude,
                    Longitude       = b.Longitude,
                    Slug            = b.Slug,

                    TotalProjects     = b.BuilderStats != null ? b.BuilderStats.TotalProjects : 0,
                    CompletedProjects = b.BuilderStats != null ? b.BuilderStats.Completed : 0,
                    OngoingProjects   = b.BuilderStats != null ? b.BuilderStats.Ongoing : 0,
                    TotalSales        = b.BuilderStats != null ? b.BuilderStats.TotalSales : 0,
                    AvgRating         = _context.BuilderReviews
                                            .Where(r => r.BuilderID == b.BuilderID)
                                            .Average(r => (double?)r.Rating) ?? 0.0,
                    ReviewCount = _context.BuilderReviews.Count(r => r.BuilderID == b.BuilderID),

                    Specialties = b.BuilderSpecialties
                        .Select(bs => bs.Specialty.Name)
                        .ToList(),

                    Awards = b.BuilderAwards
                        .Select(a => new BuilderAwardDto
                        {
                            AwardID     = a.AwardID,
                            Title       = a.Title,
                            Year        = a.Year,
                            Description = a.Description
                        })
                        .ToList(),

                    Projects = b.BuilderProjects
                        .Where(p => p.IsActive)
                        .OrderByDescending(p => p.IsFeatured)
                        .ThenByDescending(p => p.CreatedAt)
                        .Select(p => new BuilderProjectDto
                        {
                            ProjectID       = p.ProjectID,
                            Title           = p.Title,
                            Description     = p.Description,
                            Location        = p.Location,
                            PriceRangeStart = p.PriceRangeStart,
                            PriceRangeEnd   = p.PriceRangeEnd,
                            PriceNote       = p.PriceNote,
                            ProjectType     = p.ProjectType,
                            Status          = p.Status,
                            UnitsTotal      = p.UnitsTotal,
                            UnitsAvailable  = p.UnitsAvailable,
                            IsFeatured      = p.IsFeatured,
                            StartDate       = p.StartDate,
                            EndDate         = p.EndDate,
                            Media = p.ProjectMedia
                                .OrderBy(m => m.DisplayOrder)
                                .Select(m => new ProjectMediaDto
                                {
                                    MediaID      = m.MediaID,
                                    URL          = m.URL,
                                    MediaType    = m.MediaType,
                                    Caption      = m.Caption,
                                    DisplayOrder = m.DisplayOrder,
                                    IsHero       = m.IsHero
                                })
                                .ToList()
                        })
                        .ToList(),

                    Reviews = b.BuilderReviews
                        .OrderByDescending(r => r.CreatedAt)
                        .Select(r => new BuilderReviewDto
                        {
                            ReviewID         = r.ReviewID,
                            ReviewerName     = r.ReviewerName,
                            ReviewerImageURL = r.ReviewerImageURL,
                            Rating           = r.Rating,
                            Title            = r.Title,
                            Comment          = r.Comment,
                            HelpfulCount     = r.HelpfulCount,
                            CreatedAt        = r.CreatedAt
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<BuilderReviewDto>> GetBuilderReviewsAsync(int builderId)
        {
            return await _context.BuilderReviews
                .AsNoTracking()
                .Where(r => r.BuilderID == builderId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new BuilderReviewDto
                {
                    ReviewID         = r.ReviewID,
                    ReviewerName     = r.ReviewerName,
                    ReviewerImageURL = r.ReviewerImageURL,
                    Rating           = r.Rating,
                    Title            = r.Title,
                    Comment          = r.Comment,
                    HelpfulCount     = r.HelpfulCount,
                    CreatedAt        = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<bool> HasUserReviewedBuilderAsync(int builderId, int reviewerId)
        {
            return await _context.BuilderReviews
                .AnyAsync(r => r.BuilderID == builderId && r.ReviewerID == reviewerId);
        }

        public async Task<int?> GetBuilderUserIdAsync(int builderId)
        {
            return await _context.Builders
                .AsNoTracking()
                .Where(b => b.BuilderID == builderId && b.IsActive && b.User.IsActive)
                .Select(b => (int?)b.UserID)
                .FirstOrDefaultAsync();
        }

        public async Task AddReviewAsync(BuilderReview review)
        {
            await _context.BuilderReviews.AddAsync(review);
        }

        public async Task AddInquiryAsync(BuilderContactInquiry inquiry)
        {
            await _context.BuilderContactInquiries.AddAsync(inquiry);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<BuilderDashboardDto?> GetBuilderDashboardAsync(int builderId)
        {
            var builder = await _context.Builders
                .AsNoTracking()
                .Where(b => b.BuilderID == builderId)
                .Select(b => new
                {
                    b.BuilderID,
                    CompanyName = b.CompanyName ?? b.User.FullName,
                    LogoURL     = b.LogoURL ?? b.User.ProfilePictureURL,
                    b.IsVerified,
                    TotalSales  = b.BuilderStats != null ? b.BuilderStats.TotalSales : 0,
                    AvgRating   = _context.BuilderReviews
                                    .Where(r => r.BuilderID == b.BuilderID)
                                    .Average(r => (double?)r.Rating) ?? 0.0
                })
                .FirstOrDefaultAsync();

            if (builder == null)
                return null;

            var projectCounts = await _context.BuilderProjects
                .Where(p => p.BuilderID == builderId)
                .GroupBy(p => 1)
                .Select(g => new
                {
                    Total     = g.Count(),
                    // DB values are lower-case (CHK_BuilderProjects_Status)
                    Ongoing   = g.Count(p => p.Status == "ongoing"),
                    Completed = g.Count(p => p.Status == "completed"),
                    Inactive  = g.Count(p => !p.IsActive)
                })
                .FirstOrDefaultAsync();

            var reviewCount = await _context.BuilderReviews.CountAsync(r => r.BuilderID == builderId);

            var totalInquiries = await _context.BuilderContactInquiries.CountAsync(i => i.BuilderID == builderId);
            var newInquiries   = await _context.BuilderContactInquiries.CountAsync(i => i.BuilderID == builderId && (i.Status == "New" || i.Status == "new"));

            var recentProjects = await _context.BuilderProjects
                .AsNoTracking()
                .Where(p => p.BuilderID == builderId)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new BuilderProjectListItemDto
                {
                    ProjectID       = p.ProjectID,
                    BuilderID       = p.BuilderID,
                    Title           = p.Title,
                    Description     = p.Description,
                    Location        = p.Location,
                    PriceRangeStart = p.PriceRangeStart,
                    PriceRangeEnd   = p.PriceRangeEnd,
                    PriceNote       = p.PriceNote,
                    ProjectType     = p.ProjectType,
                    Status          = p.Status,
                    UnitsTotal      = p.UnitsTotal,
                    UnitsAvailable  = p.UnitsAvailable,
                    IsFeatured      = p.IsFeatured,
                    IsActive        = p.IsActive,
                    StartDate       = p.StartDate,
                    EndDate         = p.EndDate,
                    CreatedAt       = p.CreatedAt,
                    UpdatedAt       = p.UpdatedAt
                })
                .ToListAsync();

            var recentInquiries = await _context.BuilderContactInquiries
                .AsNoTracking()
                .Where(i => i.BuilderID == builderId)
                .OrderByDescending(i => i.CreatedAt)
                .Take(5)
                .Select(i => new BuilderInquiryDto
                {
                    InquiryID     = i.InquiryID,
                    BuilderID     = i.BuilderID,
                    InquirerName  = i.Name,
                    InquirerEmail = i.Email,
                    InquirerPhone = i.Phone,
                    Message       = i.Message,
                    Status        = i.Status,
                    CreatedAt     = i.CreatedAt
                })
                .ToListAsync();

            return new BuilderDashboardDto
            {
                BuilderID         = builder.BuilderID,
                CompanyName       = builder.CompanyName,
                LogoURL           = builder.LogoURL,
                IsVerified        = builder.IsVerified,
                TotalProjects     = projectCounts?.Total ?? 0,
                OngoingProjects   = projectCounts?.Ongoing ?? 0,
                CompletedProjects = projectCounts?.Completed ?? 0,
                InactiveProjects  = projectCounts?.Inactive ?? 0,
                TotalSales        = builder.TotalSales,
                AvgRating         = builder.AvgRating,
                ReviewCount       = reviewCount,
                TotalInquiries    = totalInquiries,
                NewInquiries      = newInquiries,
                RecentProjects    = recentProjects,
                RecentInquiries   = recentInquiries
            };
        }

        public async Task<List<BuilderProjectListItemDto>> GetProjectsByBuilderIdAsync(int builderId)
        {
            return await _context.BuilderProjects
                .AsNoTracking()
                .Where(p => p.BuilderID == builderId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new BuilderProjectListItemDto
                {
                    ProjectID       = p.ProjectID,
                    BuilderID       = p.BuilderID,
                    Title           = p.Title,
                    Description     = p.Description,
                    Location        = p.Location,
                    PriceRangeStart = p.PriceRangeStart,
                    PriceRangeEnd   = p.PriceRangeEnd,
                    PriceNote       = p.PriceNote,
                    ProjectType     = p.ProjectType,
                    Status          = p.Status,
                    UnitsTotal      = p.UnitsTotal,
                    UnitsAvailable  = p.UnitsAvailable,
                    IsFeatured      = p.IsFeatured,
                    IsActive        = p.IsActive,
                    StartDate       = p.StartDate,
                    EndDate         = p.EndDate,
                    CreatedAt       = p.CreatedAt,
                    UpdatedAt       = p.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<List<BuilderInquiryDto>> GetInquiriesByBuilderIdAsync(int builderId)
        {
            return await _context.BuilderContactInquiries
                .AsNoTracking()
                .Where(i => i.BuilderID == builderId)
                .OrderByDescending(i => i.CreatedAt)
                .Select(i => new BuilderInquiryDto
                {
                    InquiryID     = i.InquiryID,
                    BuilderID     = i.BuilderID,
                    InquirerName  = i.Name,
                    InquirerEmail = i.Email,
                    InquirerPhone = i.Phone,
                    Message       = i.Message,
                    Status        = i.Status,
                    CreatedAt     = i.CreatedAt
                })
                .ToListAsync();
        }
    }
}
