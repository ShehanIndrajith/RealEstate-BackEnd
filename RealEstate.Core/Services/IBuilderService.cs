using RealEstate.Shared.DTOs.Builder;

namespace RealEstate.Core.Services
{
    public interface IBuilderService
    {
        Task<List<BuilderListItemDto>> GetAllBuildersAsync();
        Task<BuilderProfileDto?> GetBuilderProfileByIdAsync(int builderId);
        Task<CreateProjectResponse> AddProjectAsync(CreateProjectRequest request, int userId);

        // Reviews
        Task<List<BuilderReviewDto>> GetBuilderReviewsAsync(int builderId);
        Task<BuilderReviewDto> SubmitBuilderReviewAsync(int builderId, int reviewerId, SubmitBuilderReviewRequest request);
        Task<BuilderInquiryDto> SubmitInquiryAsync(int builderId, SubmitBuilderInquiryRequest request);

        // --- dashboard (scoped to the logged-in builder, resolved from userId) ---
        Task<BuilderDashboardDto?> GetMyDashboardAsync(int userId);
        Task<List<BuilderProjectListItemDto>> GetMyProjectsAsync(int userId);
        Task<List<BuilderInquiryDto>> GetMyInquiriesAsync(int userId);
    }
}
