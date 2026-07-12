using RealEstate.Shared.DTOs.Admin;

namespace RealEstate.Core.Interfaces
{
    public interface IAdminRepository
    {
        // --- dashboard ---
        Task<DashboardStatsDto> GetDashboardStatsAsync();

        // --- properties ---
        Task<List<AdminPropertyListItemDto>> GetAllPropertiesAsync();
        Task<bool> ApprovePropertyAsync(int propertyId);
        Task<bool> RejectPropertyAsync(int propertyId);
        Task<bool> DeletePropertyAsync(int propertyId);

        // --- agents / builders ---
        Task<bool> SetAgentVerifiedAsync(int agentId, bool isVerified);
        Task<bool> SetBuilderVerifiedAsync(int builderId, bool isVerified);

        // --- reviews ---
        Task<List<AdminReviewListItemDto>> GetAllReviewsAsync();
        Task<bool> DeleteAgentReviewAsync(int reviewId);
        Task<bool> DeleteBuilderReviewAsync(int reviewId);

        // --- users ---
        Task<List<AdminUserListItemDto>> GetAllUsersAsync();
        Task<bool> SetUserActiveAsync(int userId, bool isActive);
        Task<bool> DeleteUserAsync(int userId);
    }
}
