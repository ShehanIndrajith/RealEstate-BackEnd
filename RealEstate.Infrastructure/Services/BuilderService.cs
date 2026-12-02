using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Builder;

namespace RealEstate.Infrastructure.Services
{
    public class BuilderService : IBuilderService
    {
        private readonly IBuilderRepository _builderRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICloudinaryService _cloudinaryService;

        public BuilderService(
            IBuilderRepository builderRepository,
            IUserRepository userRepository,
            ICloudinaryService cloudinaryService)
        {
            _builderRepository = builderRepository;
            _userRepository    = userRepository;
            _cloudinaryService = cloudinaryService;
        }

        // The UI uses Ongoing / Completed / Upcoming, but the DB CHECK constraint
        // (CHK_BuilderProjects_Status) only allows 'planned','ongoing','completed','paused'.
        // Saving "Upcoming" used to fail with a SQL error.
        private static string ToDbStatus(string uiStatus) => uiStatus.Trim().ToLowerInvariant() switch
        {
            "upcoming"  => "planned",
            "planned"   => "planned",
            "ongoing"   => "ongoing",
            "completed" => "completed",
            "paused"    => "paused",
            _ => throw new ArgumentException("Invalid Status. Allowed values: Ongoing, Completed, Upcoming")
        };

        private static string? ToDisplayStatus(string? dbStatus) => dbStatus?.Trim().ToLowerInvariant() switch
        {
            "planned"   => "Upcoming",
            "upcoming"  => "Upcoming",
            "ongoing"   => "Ongoing",
            "completed" => "Completed",
            "paused"    => "Paused",
            _ => dbStatus
        };

        public async Task<List<BuilderListItemDto>> GetAllBuildersAsync()
        {
            return await _builderRepository.GetAllBuildersAsync();
        }

        public async Task<BuilderProfileDto?> GetBuilderProfileByIdAsync(int builderId)
        {
            var profile = await _builderRepository.GetBuilderProfileByIdAsync(builderId);
            if (profile?.Projects != null)
                foreach (var p in profile.Projects)
                    p.Status = ToDisplayStatus(p.Status);
            return profile;
        }

        public async Task<CreateProjectResponse> AddProjectAsync(CreateProjectRequest request, int userId)
        {
            var dbStatus = ToDbStatus(request.Status ?? string.Empty);

            var builder = await _builderRepository.GetByUserIdAsync(userId);
            if (builder == null)
                throw new KeyNotFoundException("Builder profile not found for this user");

            // Upload each media file to Cloudinary
            var mediaList = new List<ProjectMedia>();
            if (request.MediaFiles != null && request.MediaFiles.Count > 0)
            {
                if (request.PrimaryMediaIndex < 0 || request.PrimaryMediaIndex >= request.MediaFiles.Count)
                    request.PrimaryMediaIndex = 0;

                for (int i = 0; i < request.MediaFiles.Count; i++)
                {
                    var url = await _cloudinaryService.UploadImageAsync(
                        request.MediaFiles[i], "projects/media");

                    mediaList.Add(new ProjectMedia
                    {
                        MediaType    = "image",   // CHK_ProjectMedia_MediaType: 'image','video'
                        URL          = url,
                        IsHero       = i == request.PrimaryMediaIndex,
                        DisplayOrder = i + 1,
                        UploadedAt   = DateTime.UtcNow
                    });
                }
            }

            var now = DateTime.UtcNow;
            var project = new BuilderProject
            {
                BuilderID       = builder.BuilderID,
                Title           = request.Title,
                Description     = request.Description,
                Location        = request.Location,
                PriceRangeStart = request.PriceRangeStart,
                PriceRangeEnd   = request.PriceRangeEnd,
                PriceNote       = request.PriceNote,
                ProjectType     = request.ProjectType,
                Status          = dbStatus,
                UnitsTotal      = request.UnitsTotal,
                UnitsAvailable  = request.UnitsAvailable,
                StartDate       = request.StartDate,
                EndDate         = request.EndDate,
                IsFeatured      = request.IsFeatured,
                IsActive        = true,
                CreatedAt       = now,
                UpdatedAt       = now,
                ProjectMedia    = mediaList
            };

            var projectId = await _builderRepository.AddProjectAsync(project);

            return new CreateProjectResponse
            {
                ProjectId = projectId,
                Title     = project.Title,
                Status    = ToDisplayStatus(project.Status) ?? string.Empty,
                CreatedAt = project.CreatedAt
            };
        }

        public async Task<List<BuilderReviewDto>> GetBuilderReviewsAsync(int builderId)
        {
            return await _builderRepository.GetBuilderReviewsAsync(builderId);
        }

        public async Task<BuilderReviewDto> SubmitBuilderReviewAsync(
            int builderId,
            int reviewerId,
            SubmitBuilderReviewRequest request)
        {
            var builderUserId = await _builderRepository.GetBuilderUserIdAsync(builderId);
            if (builderUserId == null)
                throw new KeyNotFoundException("Builder not found");

            if (builderUserId == reviewerId)
                throw new InvalidOperationException("Builders cannot review themselves");

            var alreadyReviewed = await _builderRepository.HasUserReviewedBuilderAsync(builderId, reviewerId);
            if (alreadyReviewed)
                throw new InvalidOperationException("You have already submitted a review for this builder");

            var reviewer = await _userRepository.GetByIdAsync(reviewerId)
                ?? throw new KeyNotFoundException("Reviewer not found");

            var review = new BuilderReview
            {
                BuilderID        = builderId,
                ReviewerID       = reviewerId,
                ReviewerName     = !string.IsNullOrWhiteSpace(request.ReviewerName)
                                       ? request.ReviewerName.Trim()
                                       : reviewer.FullName,
                ReviewerEmail    = reviewer.Email,
                ReviewerImageURL = reviewer.ProfilePictureURL ?? string.Empty,
                Rating           = request.Rating,
                Title            = request.Title?.Trim() ?? string.Empty,
                Comment          = request.Comment,
                HelpfulCount     = 0,
                CreatedAt        = DateTime.UtcNow
            };

            await _builderRepository.AddReviewAsync(review);
            await _builderRepository.SaveChangesAsync();

            return new BuilderReviewDto
            {
                ReviewID         = review.ReviewID,
                ReviewerName     = review.ReviewerName,
                ReviewerImageURL = review.ReviewerImageURL,
                Rating           = review.Rating,
                Title            = review.Title,
                Comment          = review.Comment,
                HelpfulCount     = review.HelpfulCount,
                CreatedAt        = review.CreatedAt
            };
        }

        public async Task<BuilderInquiryDto> SubmitInquiryAsync(int builderId, SubmitBuilderInquiryRequest request)
        {
            var builderUserId = await _builderRepository.GetBuilderUserIdAsync(builderId);
            if (builderUserId == null)
                throw new KeyNotFoundException("Builder not found");

            var message = request.Message.Trim();
            if (!string.IsNullOrWhiteSpace(request.ProjectTitle))
                message = $"[Project: {request.ProjectTitle.Trim()}] {message}";

            var inquiry = new BuilderContactInquiry
            {
                BuilderID = builderId,
                Name      = request.Name.Trim(),
                Email     = request.Email.Trim(),
                Phone     = request.Phone?.Trim() ?? string.Empty,
                Message   = message,
                Status    = "New",
                CreatedAt = DateTime.UtcNow
            };

            await _builderRepository.AddInquiryAsync(inquiry);
            await _builderRepository.SaveChangesAsync();

            return new BuilderInquiryDto
            {
                InquiryID     = inquiry.InquiryID,
                BuilderID     = inquiry.BuilderID,
                InquirerName  = inquiry.Name,
                InquirerEmail = inquiry.Email,
                InquirerPhone = inquiry.Phone,
                Message       = inquiry.Message,
                Status        = inquiry.Status,
                CreatedAt     = inquiry.CreatedAt
            };
        }

        public async Task<BuilderDashboardDto?> GetMyDashboardAsync(int userId)
        {
            var builder = await _builderRepository.GetByUserIdAsync(userId);
            if (builder == null)
                return null;

            var dashboard = await _builderRepository.GetBuilderDashboardAsync(builder.BuilderID);
            if (dashboard?.RecentProjects != null)
                foreach (var p in dashboard.RecentProjects)
                    p.Status = ToDisplayStatus(p.Status);
            return dashboard;
        }

        public async Task<List<BuilderProjectListItemDto>> GetMyProjectsAsync(int userId)
        {
            var builder = await _builderRepository.GetByUserIdAsync(userId);
            if (builder == null)
                return new List<BuilderProjectListItemDto>();

            var projects = await _builderRepository.GetProjectsByBuilderIdAsync(builder.BuilderID);
            foreach (var p in projects)
                p.Status = ToDisplayStatus(p.Status);
            return projects;
        }

        public async Task<List<BuilderInquiryDto>> GetMyInquiriesAsync(int userId)
        {
            var builder = await _builderRepository.GetByUserIdAsync(userId);
            if (builder == null)
                return new List<BuilderInquiryDto>();

            return await _builderRepository.GetInquiriesByBuilderIdAsync(builder.BuilderID);
        }
    }
}
