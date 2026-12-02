using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Agent;
using RealEstate.Shared.DTOs.Property;

namespace RealEstate.Infrastructure.Services
{
    public class AgentService : IAgentService
    {
        private readonly IAgentRepository _agentRepository;
        private readonly IUserRepository _userRepository;

        public AgentService(IAgentRepository agentRepository, IUserRepository userRepository)
        {
            _agentRepository = agentRepository;
            _userRepository  = userRepository;
        }

        public async Task<List<AgentListItemDto>> GetAllAgentsAsync()
        {
            return await _agentRepository.GetAllAgentsAsync();
        }

        public async Task<AgentProfileDto?> GetAgentProfileByIdAsync(int agentId)
        {
            return await _agentRepository.GetAgentProfileByIdAsync(agentId);
        }

        public async Task<List<AgentReviewDto>> GetAgentReviewsAsync(int agentId)
        {
            return await _agentRepository.GetAgentReviewsAsync(agentId);
        }

        public async Task<AgentReviewDto> SubmitAgentReviewAsync(
            int agentId,
            int reviewerId,
            SubmitAgentReviewRequest request)
        {
            if (!await _agentRepository.AgentExistsAsync(agentId))
                throw new KeyNotFoundException("Agent not found");

            var agent = await _agentRepository.GetByUserIdAsync(reviewerId);
            if (agent != null && agent.AgentID == agentId)
                throw new InvalidOperationException("Agents cannot review themselves");

            var alreadyReviewed = await _agentRepository.HasUserReviewedAgentAsync(agentId, reviewerId);
            if (alreadyReviewed)
                throw new InvalidOperationException("You have already submitted a review for this agent");

            var reviewer = await _userRepository.GetByIdAsync(reviewerId)
                ?? throw new KeyNotFoundException("Reviewer not found");

            var review = new AgentReview
            {
                AgentID      = agentId,
                ReviewerID   = reviewerId,
                ReviewerName = request.ReviewerName?.Trim().Length > 0
                                   ? request.ReviewerName.Trim()
                                   : reviewer.FullName,
                ReviewerImage = reviewer.ProfilePictureURL ?? string.Empty,
                Rating        = request.Rating,
                Comment       = request.Comment,
                HelpfulCount  = 0,
                ReviewDate    = DateTime.UtcNow,
                CreatedAt     = DateTime.UtcNow
            };

            await _agentRepository.AddReviewAsync(review);
            await _agentRepository.SaveChangesAsync();

            return new AgentReviewDto
            {
                ReviewID      = review.ReviewID,
                ReviewerName  = review.ReviewerName,
                ReviewerImage = review.ReviewerImage,
                Rating        = review.Rating,
                Comment       = review.Comment,
                HelpfulCount  = review.HelpfulCount,
                ReviewDate    = review.ReviewDate,
                CreatedAt     = review.CreatedAt
            };
        }

        public async Task<AgentDashboardDto?> GetMyDashboardAsync(int userId)
        {
            var agent = await _agentRepository.GetByUserIdAsync(userId);
            if (agent == null)
                return null;

            return await _agentRepository.GetAgentDashboardAsync(agent.AgentID);
        }

        public async Task<List<PropertyListItemDto>> GetMyPropertiesAsync(int userId)
        {
            var agent = await _agentRepository.GetByUserIdAsync(userId);
            if (agent == null)
                return new List<PropertyListItemDto>();

            return await _agentRepository.GetPropertiesByAgentIdAsync(agent.AgentID);
        }

        public async Task<List<AgentInquiryDto>> GetMyInquiriesAsync(int userId)
        {
            var agent = await _agentRepository.GetByUserIdAsync(userId);
            if (agent == null)
                return new List<AgentInquiryDto>();

            return await _agentRepository.GetInquiriesByAgentIdAsync(agent.AgentID);
        }
    }
}
