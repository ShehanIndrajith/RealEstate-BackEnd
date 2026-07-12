using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Agent;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Agent
{
    [ApiController]
    [Route("api/agents")]
    public class AgentController : ControllerBase
    {
        private readonly IAgentService _agentService;

        public AgentController(IAgentService agentService)
        {
            _agentService = agentService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAgents()
        {
            var agents = await _agentService.GetAllAgentsAsync();

            if (agents == null || !agents.Any())
                return Ok(new { message = "No agents found", data = agents });

            return Ok(new
            {
                message = "Agents retrieved successfully",
                data = agents
            });
        }

        [HttpGet("{agentId:int}")]
        public async Task<IActionResult> GetAgentById(int agentId)
        {
            if (agentId <= 0)
                return BadRequest(new { message = "AgentID must be greater than zero" });

            var agent = await _agentService.GetAgentProfileByIdAsync(agentId);

            if (agent == null)
                return NotFound(new { message = "Agent not found" });

            return Ok(new
            {
                message = "Agent retrieved successfully",
                data = agent
            });
        }

        [HttpGet("{agentId:int}/reviews")]
        public async Task<IActionResult> GetAgentReviews(int agentId)
        {
            if (agentId <= 0)
                return BadRequest(new { message = "AgentID must be greater than zero" });

            var reviews = await _agentService.GetAgentReviewsAsync(agentId);

            return Ok(new
            {
                message = reviews.Any() ? "Reviews retrieved successfully" : "No reviews found",
                data = reviews
            });
        }

        [Authorize]
        [HttpPost("{agentId:int}/reviews")]
        public async Task<IActionResult> SubmitReview(int agentId, [FromBody] SubmitAgentReviewRequest request)
        {
            if (agentId <= 0)
                return BadRequest(new { message = "AgentID must be greater than zero" });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var reviewerId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                var review = await _agentService.SubmitAgentReviewAsync(agentId, reviewerId, request);
                return CreatedAtAction(
                    nameof(GetAgentReviews),
                    new { agentId },
                    new { message = "Review submitted successfully", data = review });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Agent")]
        [HttpGet("me/dashboard")]
        public async Task<IActionResult> GetMyDashboard()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            var dashboard = await _agentService.GetMyDashboardAsync(userId.Value);
            if (dashboard == null)
                return NotFound(new { message = "Agent profile not found for this user" });

            return Ok(new { message = "Dashboard retrieved successfully", data = dashboard });
        }

        [Authorize(Roles = "Agent")]
        [HttpGet("me/properties")]
        public async Task<IActionResult> GetMyProperties()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            var properties = await _agentService.GetMyPropertiesAsync(userId.Value);
            return Ok(new
            {
                message = properties.Any() ? "Properties retrieved successfully" : "No properties found",
                data = properties
            });
        }

        [Authorize(Roles = "Agent")]
        [HttpGet("me/inquiries")]
        public async Task<IActionResult> GetMyInquiries()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            var inquiries = await _agentService.GetMyInquiriesAsync(userId.Value);
            return Ok(new
            {
                message = inquiries.Any() ? "Inquiries retrieved successfully" : "No inquiries found",
                data = inquiries
            });
        }

        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
                return null;

            return userId;
        }
    }
}
