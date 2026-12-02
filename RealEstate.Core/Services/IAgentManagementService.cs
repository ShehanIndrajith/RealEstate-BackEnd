using Microsoft.AspNetCore.Http;
using RealEstate.Shared.DTOs.Agent;

namespace RealEstate.Core.Services
{
    // Self-service management for the logged-in agent (resolved from the JWT user id).
    // Every method throws KeyNotFoundException when the agent or the item doesn't exist / isn't theirs.
    public interface IAgentManagementService
    {
        Task<AgentPropertyEditDto> GetMyPropertyForEditAsync(int userId, int propertyId);

        // (Republishing an inactive/expired listing now goes through IBillingService.PublishPropertyAsync)

        Task<AgentInquiryDto> UpdateInquiryStatusAsync(int userId, int inquiryId, string status);

        // Uploads a new profile photo and saves it on the user; returns the new URL
        Task<string> UploadProfilePhotoAsync(int userId, IFormFile file);
    }
}
