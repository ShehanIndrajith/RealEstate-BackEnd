using Microsoft.AspNetCore.Http;
using RealEstate.Shared.DTOs.Builder;

namespace RealEstate.Core.Services
{
    // Self-service management for the logged-in builder (resolved from the JWT user id).
    // Methods throw KeyNotFoundException when the builder or the item doesn't exist / isn't theirs,
    // and ArgumentException for invalid input.
    public interface IBuilderManagementService
    {
        // Projects
        Task<BuilderProjectEditDto> GetMyProjectForEditAsync(int userId, int projectId);
        Task<BuilderProjectEditDto> UpdateProjectAsync(int userId, int projectId, UpdateProjectRequest request);
        Task SetProjectActiveAsync(int userId, int projectId, bool isActive);

        // Inquiries
        Task<BuilderInquiryDto> UpdateInquiryStatusAsync(int userId, int inquiryId, string status);

        // Specialties
        Task<List<string>> GetAllSpecialtyNamesAsync();
        Task<List<string>> GetMySpecialtiesAsync(int userId);
        Task<List<string>> UpdateMySpecialtiesAsync(int userId, List<string> specialties);

        // Awards
        Task<List<BuilderAwardDto>> GetMyAwardsAsync(int userId);
        Task<BuilderAwardDto> AddAwardAsync(int userId, SaveAwardRequest request);
        Task<BuilderAwardDto> UpdateAwardAsync(int userId, int awardId, SaveAwardRequest request);
        Task DeleteAwardAsync(int userId, int awardId);

        // Logo (also used as the account's profile picture); returns the new URL
        Task<string> UploadLogoAsync(int userId, IFormFile file);
    }
}
