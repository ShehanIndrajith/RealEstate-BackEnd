using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Common;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Agent
{
    // Self-service endpoints for the logged-in agent.
    // (Dashboard / list endpoints live in AgentController under the same /api/agents/me prefix.)
    [ApiController]
    [Route("api/agents/me")]
    [Authorize(Roles = "Agent")]
    public class AgentManagementController : ControllerBase
    {
        private readonly IAgentManagementService _service;

        public AgentManagementController(IAgentManagementService service)
        {
            _service = service;
        }

        // GET /api/agents/me/properties/{propertyId} — full data for the Edit Property form (any status)
        [HttpGet("properties/{propertyId:int}")]
        public Task<IActionResult> GetPropertyForEdit(int propertyId) =>
            Run(async userId => Ok(new
            {
                message = "Property retrieved successfully",
                data = await _service.GetMyPropertyForEditAsync(userId, propertyId)
            }));

        // PATCH /api/agents/me/inquiries/{inquiryId}/status  { "status": "In Progress" }
        [HttpPatch("inquiries/{inquiryId:int}/status")]
        public Task<IActionResult> UpdateInquiryStatus(int inquiryId, [FromBody] UpdateInquiryStatusRequest request) =>
            Run(async userId => Ok(new
            {
                message = "Inquiry updated",
                data = await _service.UpdateInquiryStatusAsync(userId, inquiryId, request.Status)
            }));

        // POST /api/agents/me/photo (multipart/form-data, field "file")
        [HttpPost("photo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public Task<IActionResult> UploadPhoto(IFormFile file) =>
            Run(async userId => Ok(new
            {
                message = "Profile photo updated",
                data = new PhotoUploadResponse { Url = await _service.UploadProfilePhotoAsync(userId, file) }
            }));

        // ------------------------------------------------------------------ helpers

        private async Task<IActionResult> Run(Func<int, Task<IActionResult>> action)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (claim == null || !int.TryParse(claim.Value, out var userId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                return await action(userId);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
