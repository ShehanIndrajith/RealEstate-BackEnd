 using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Builder;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Builder
{
    [ApiController]
    [Route("api/builders")]
    public class BuilderController : ControllerBase
    {
        private readonly IBuilderService _builderService;

        public BuilderController(IBuilderService builderService)
        {
            _builderService = builderService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllBuilders()
        {
            var builders = await _builderService.GetAllBuildersAsync();

            if (builders == null || !builders.Any())
                return Ok(new { message = "No builders found", data = builders });

            return Ok(new
            {
                message = "Builders retrieved successfully",
                data = builders
            });
        }

        [HttpGet("{builderId:int}")]
        public async Task<IActionResult> GetBuilderById(int builderId)
        {
            if (builderId <= 0)
                return BadRequest(new { message = "BuilderID must be greater than zero" });

            var builder = await _builderService.GetBuilderProfileByIdAsync(builderId);

            if (builder == null)
                return NotFound(new { message = "Builder not found" });

            return Ok(new
            {
                message = "Builder retrieved successfully",
                data = builder
            });
        }

        [HttpGet("{builderId:int}/reviews")]
        public async Task<IActionResult> GetBuilderReviews(int builderId)
        {
            if (builderId <= 0)
                return BadRequest(new { message = "BuilderID must be greater than zero" });

            var reviews = await _builderService.GetBuilderReviewsAsync(builderId);

            return Ok(new
            {
                message = reviews.Any() ? "Reviews retrieved successfully" : "No reviews found",
                data = reviews
            });
        }

        [Authorize]
        [HttpPost("{builderId:int}/reviews")]
        public async Task<IActionResult> SubmitReview(
            int builderId,
            [FromBody] SubmitBuilderReviewRequest request)
        {
            if (builderId <= 0)
                return BadRequest(new { message = "BuilderID must be greater than zero" });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var reviewerId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                var review = await _builderService.SubmitBuilderReviewAsync(builderId, reviewerId, request);
                return CreatedAtAction(
                    nameof(GetBuilderReviews),
                    new { builderId },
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

        // Public "Contact Builder" form (previously the form only pretended to send)
        [HttpPost("{builderId:int}/inquiries")]
        public async Task<IActionResult> SubmitInquiry(int builderId, [FromBody] SubmitBuilderInquiryRequest request)
        {
            if (builderId <= 0)
                return BadRequest(new { message = "BuilderID must be greater than zero" });

            try
            {
                var inquiry = await _builderService.SubmitInquiryAsync(builderId, request);
                return StatusCode(201, new { message = "Inquiry submitted successfully", data = inquiry });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Builder")]
        [HttpPost("projects")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> AddProject([FromForm] CreateProjectRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                var result = await _builderService.AddProjectAsync(request, userId.Value);
                return StatusCode(201, new
                {
                    message = "Project created successfully",
                    data = result
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Builder")]
        [HttpGet("me/dashboard")]
        public async Task<IActionResult> GetMyDashboard()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            var dashboard = await _builderService.GetMyDashboardAsync(userId.Value);
            if (dashboard == null)
                return NotFound(new { message = "Builder profile not found for this user" });

            return Ok(new { message = "Dashboard retrieved successfully", data = dashboard });
        }

        [Authorize(Roles = "Builder")]
        [HttpGet("me/projects")]
        public async Task<IActionResult> GetMyProjects()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            var projects = await _builderService.GetMyProjectsAsync(userId.Value);
            return Ok(new
            {
                message = projects.Any() ? "Projects retrieved successfully" : "No projects found",
                data = projects
            });
        }

        [Authorize(Roles = "Builder")]
        [HttpGet("me/inquiries")]
        public async Task<IActionResult> GetMyInquiries()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            var inquiries = await _builderService.GetMyInquiriesAsync(userId.Value);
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
