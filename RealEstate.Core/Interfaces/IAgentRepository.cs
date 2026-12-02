using RealEstate.Core.Entities;
using RealEstate.Shared.DTOs.Agent;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Core.Interfaces
{
    public interface IAgentRepository
    {
        Task AddAsync(Agent agent);
        Task AddAgentExpertisesIfNotExistsAsync(int agentId, List<string> expertises);
        Task SyncAgentExpertisesAsync(int agentId, List<string> expertises);
        Task<Agent?> GetByUserIdAsync(int userId);
        Task<bool> AgentExistsAsync(int agentId);
        Task<List<AgentListItemDto>> GetAllAgentsAsync();
        Task<AgentProfileDto?> GetAgentProfileByIdAsync(int agentId);
        Task<List<AgentReviewDto>> GetAgentReviewsAsync(int agentId);
        Task<bool> HasUserReviewedAgentAsync(int agentId, int reviewerId);
        Task AddReviewAsync(AgentReview review);
        Task SaveChangesAsync();

        // --- dashboard ---
        Task<AgentDashboardDto?> GetAgentDashboardAsync(int agentId);
        Task<List<PropertyListItemDto>> GetPropertiesByAgentIdAsync(int agentId);
        Task<List<AgentInquiryDto>> GetInquiriesByAgentIdAsync(int agentId);
    }
}
