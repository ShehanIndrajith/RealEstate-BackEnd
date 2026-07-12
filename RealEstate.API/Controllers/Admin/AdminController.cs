using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Admin;

namespace RealEstate.API.Controllers.Admin
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var stats = await _adminService.GetDashboardStatsAsync();
            return Ok(new { message = "Dashboard stats retrieved successfully", data = stats });
        }

        // --- Properties ---

        [HttpGet("properties")]
        public async Task<IActionResult> GetAllProperties()
        {
            var properties = await _adminService.GetAllPropertiesAsync();
            return Ok(new { message = "Properties retrieved successfully", data = properties });
        }

        [HttpPatch("properties/{propertyId:int}/approve")]
        public async Task<IActionResult> ApproveProperty(int propertyId)
        {
            var updated = await _adminService.ApprovePropertyAsync(propertyId);
            if (!updated) return NotFound(new { message = "Property not found" });
            return Ok(new { message = "Property approved successfully" });
        }

        [HttpPatch("properties/{propertyId:int}/reject")]
        public async Task<IActionResult> RejectProperty(int propertyId)
        {
            var updated = await _adminService.RejectPropertyAsync(propertyId);
            if (!updated) return NotFound(new { message = "Property not found" });
            return Ok(new { message = "Property rejected successfully" });
        }

        [HttpDelete("properties/{propertyId:int}")]
        public async Task<IActionResult> DeleteProperty(int propertyId)
        {
            var deleted = await _adminService.DeletePropertyAsync(propertyId);
            if (!deleted) return NotFound(new { message = "Property not found" });
            return Ok(new { message = "Property deleted successfully" });
        }

        // --- Agents / Builders verification ---

        [HttpPatch("agents/{agentId:int}/verify")]
        public async Task<IActionResult> SetAgentVerified(int agentId, [FromBody] ToggleVerifiedRequest request)
        {
            var updated = await _adminService.SetAgentVerifiedAsync(agentId, request.IsVerified);
            if (!updated) return NotFound(new { message = "Agent not found" });
            return Ok(new { message = "Agent verification updated successfully" });
        }

        [HttpPatch("builders/{builderId:int}/verify")]
        public async Task<IActionResult> SetBuilderVerified(int builderId, [FromBody] ToggleVerifiedRequest request)
        {
            var updated = await _adminService.SetBuilderVerifiedAsync(builderId, request.IsVerified);
            if (!updated) return NotFound(new { message = "Builder not found" });
            return Ok(new { message = "Builder verification updated successfully" });
        }

        // --- Reviews ---

        [HttpGet("reviews")]
        public async Task<IActionResult> GetAllReviews()
        {
            var reviews = await _adminService.GetAllReviewsAsync();
            return Ok(new { message = "Reviews retrieved successfully", data = reviews });
        }

        [HttpDelete("reviews/{reviewId:int}")]
        public async Task<IActionResult> DeleteReview(int reviewId, [FromQuery] string type)
        {
            var deleted = await _adminService.DeleteReviewAsync(reviewId, type);
            if (!deleted) return NotFound(new { message = "Review not found" });
            return Ok(new { message = "Review deleted successfully" });
        }

        // --- Users ---

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _adminService.GetAllUsersAsync();
            return Ok(new { message = "Users retrieved successfully", data = users });
        }

        [HttpPatch("users/{userId:int}/status")]
        public async Task<IActionResult> SetUserActive(int userId, [FromBody] ToggleActiveRequest request)
        {
            var updated = await _adminService.SetUserActiveAsync(userId, request.IsActive);
            if (!updated) return NotFound(new { message = "User not found" });
            return Ok(new { message = "User status updated successfully" });
        }

        [HttpDelete("users/{userId:int}")]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            var deleted = await _adminService.DeleteUserAsync(userId);
            if (!deleted) return NotFound(new { message = "User not found" });
            return Ok(new { message = "User deleted successfully" });
        }
    }
}
