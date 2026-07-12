using RealEstate.Shared.DTOs.Admin;

namespace RealEstate.Core.Services
{
    public interface IAdminService
    {
        Task<DashboardStatsDto> GetDashboardStatsAsync();

        Task<List<AdminPropertyListItemDto>> GetAllPropertiesAsync();
        Task<bool> ApprovePropertyAsync(int propertyId);
        Task<bool> RejectPropertyAsync(int propertyId);
        Task<bool> DeletePropertyAsync(int propertyId);

        Task<bool> SetAgentVerifiedAsync(int agentId, bool isVerified);
        Task<bool> SetBuilderVerifiedAsync(int builderId, bool isVerified);

        Task<List<AdminReviewListItemDto>> GetAllReviewsAsync();
        Task<bool> DeleteReviewAsync(int reviewId, string targetType);

        Task<List<AdminUserListItemDto>> GetAllUsersAsync();
        Task<bool> SetUserActiveAsync(int userId, bool isActive);
        Task<bool> DeleteUserAsync(int userId);
    }
}
