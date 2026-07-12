using RealEstate.Shared.DTOs.Agent;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Core.Services
{
    public interface IAgentService
    {
        Task<List<AgentListItemDto>> GetAllAgentsAsync();
        Task<AgentProfileDto?> GetAgentProfileByIdAsync(int agentId);
        Task<List<AgentReviewDto>> GetAgentReviewsAsync(int agentId);
        Task<AgentReviewDto> SubmitAgentReviewAsync(int agentId, int reviewerId, SubmitAgentReviewRequest request);

        // --- dashboard (scoped to the logged-in agent, resolved from userId) ---
        Task<AgentDashboardDto?> GetMyDashboardAsync(int userId);
        Task<List<PropertyListItemDto>> GetMyPropertiesAsync(int userId);
        Task<List<AgentInquiryDto>> GetMyInquiriesAsync(int userId);
    }
}
