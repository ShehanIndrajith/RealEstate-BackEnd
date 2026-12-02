using RealEstate.Core.Entities;
using RealEstate.Shared.DTOs.Builder;

namespace RealEstate.Core.Interfaces
{
    public interface IBuilderRepository
    {
        Task AddAsync(Builder builder);
        Task<int> AddProjectAsync(BuilderProject project);
        Task<Builder?> GetByUserIdAsync(int userId);
        Task<List<BuilderListItemDto>> GetAllBuildersAsync();
        Task<BuilderProfileDto?> GetBuilderProfileByIdAsync(int builderId);

        // Reviews
        Task<List<BuilderReviewDto>> GetBuilderReviewsAsync(int builderId);
        Task<bool> HasUserReviewedBuilderAsync(int builderId, int reviewerId);
        // Returns the builder's UserID if the builder exists and is active, otherwise null
        Task<int?> GetBuilderUserIdAsync(int builderId);
        Task AddReviewAsync(BuilderReview review);
        Task AddInquiryAsync(BuilderContactInquiry inquiry);
        Task SaveChangesAsync();

        // --- dashboard (scoped to the logged-in builder, resolved from userId) ---
        Task<BuilderDashboardDto?> GetBuilderDashboardAsync(int builderId);
        Task<List<BuilderProjectListItemDto>> GetProjectsByBuilderIdAsync(int builderId);
        Task<List<BuilderInquiryDto>> GetInquiriesByBuilderIdAsync(int builderId);
    }
}
