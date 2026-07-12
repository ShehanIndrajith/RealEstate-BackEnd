using RealEstate.Core.Interfaces;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Admin;

namespace RealEstate.Infrastructure.Services
{
    public class AdminService : IAdminService
    {
        private readonly IAdminRepository _adminRepository;

        public AdminService(IAdminRepository adminRepository)
        {
            _adminRepository = adminRepository;
        }

        public Task<DashboardStatsDto> GetDashboardStatsAsync()
            => _adminRepository.GetDashboardStatsAsync();

        public Task<List<AdminPropertyListItemDto>> GetAllPropertiesAsync()
            => _adminRepository.GetAllPropertiesAsync();

        public Task<bool> ApprovePropertyAsync(int propertyId)
            => _adminRepository.ApprovePropertyAsync(propertyId);

        public Task<bool> RejectPropertyAsync(int propertyId)
            => _adminRepository.RejectPropertyAsync(propertyId);

        public Task<bool> DeletePropertyAsync(int propertyId)
            => _adminRepository.DeletePropertyAsync(propertyId);

        public Task<bool> SetAgentVerifiedAsync(int agentId, bool isVerified)
            => _adminRepository.SetAgentVerifiedAsync(agentId, isVerified);

        public Task<bool> SetBuilderVerifiedAsync(int builderId, bool isVerified)
            => _adminRepository.SetBuilderVerifiedAsync(builderId, isVerified);

        public Task<List<AdminReviewListItemDto>> GetAllReviewsAsync()
            => _adminRepository.GetAllReviewsAsync();

        public Task<bool> DeleteReviewAsync(int reviewId, string targetType)
        {
            return string.Equals(targetType, "Builder", StringComparison.OrdinalIgnoreCase)
                ? _adminRepository.DeleteBuilderReviewAsync(reviewId)
                : _adminRepository.DeleteAgentReviewAsync(reviewId);
        }

        public Task<List<AdminUserListItemDto>> GetAllUsersAsync()
            => _adminRepository.GetAllUsersAsync();

        public Task<bool> SetUserActiveAsync(int userId, bool isActive)
            => _adminRepository.SetUserActiveAsync(userId, isActive);

        public Task<bool> DeleteUserAsync(int userId)
            => _adminRepository.DeleteUserAsync(userId);
    }
}
