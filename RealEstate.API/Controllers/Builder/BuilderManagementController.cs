using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Admin;
using RealEstate.Shared.DTOs.Builder;
using RealEstate.Shared.DTOs.Common;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Builder
{
    // Self-service endpoints for the logged-in builder.
    // (Dashboard / list endpoints live in BuilderController under the same /api/builders/me prefix.)
    [ApiController]
    [Route("api/builders")]
    public class BuilderManagementController : ControllerBase
    {
        private readonly IBuilderManagementService _service;

        public BuilderManagementController(IBuilderManagementService service)
        {
            _service = service;
        }

        // GET /api/builders/specialties — public lookup list (suggestions for the profile form)
        [HttpGet("specialties")]
        public async Task<IActionResult> GetSpecialties() =>
            Ok(new { message = "Specialties retrieved successfully", data = await _service.GetAllSpecialtyNamesAsync() });

        // ---------------------------------------------------------------- projects

        [Authorize(Roles = "Builder")]
        [HttpGet("me/projects/{projectId:int}")]
        public Task<IActionResult> GetProjectForEdit(int projectId) =>
            Run(async userId => Ok(new
            {
                message = "Project retrieved successfully",
                data = await _service.GetMyProjectForEditAsync(userId, projectId)
            }));

        [Authorize(Roles = "Builder")]
        [HttpPut("me/projects/{projectId:int}")]
        [Consumes("multipart/form-data")]
        public Task<IActionResult> UpdateProject(int projectId, [FromForm] UpdateProjectRequest request) =>
            Run(async userId => Ok(new
            {
                message = "Project updated successfully",
                data = await _service.UpdateProjectAsync(userId, projectId, request)
            }));

        // PATCH /api/builders/me/projects/{id}/active  { "isActive": false } — hide / show on the public profile
        [Authorize(Roles = "Builder")]
        [HttpPatch("me/projects/{projectId:int}/active")]
        public Task<IActionResult> SetProjectActive(int projectId, [FromBody] ToggleActiveRequest request) =>
            Run(async userId =>
            {
                await _service.SetProjectActiveAsync(userId, projectId, request.IsActive);
                return Ok(new { message = request.IsActive ? "Project is visible again" : "Project hidden from your public profile" });
            });

        // ---------------------------------------------------------------- inquiries

        [Authorize(Roles = "Builder")]
        [HttpPatch("me/inquiries/{inquiryId:int}/status")]
        public Task<IActionResult> UpdateInquiryStatus(int inquiryId, [FromBody] UpdateInquiryStatusRequest request) =>
            Run(async userId => Ok(new
            {
                message = "Inquiry updated",
                data = await _service.UpdateInquiryStatusAsync(userId, inquiryId, request.Status)
            }));

        // ---------------------------------------------------------------- specialties

        [Authorize(Roles = "Builder")]
        [HttpGet("me/specialties")]
        public Task<IActionResult> GetMySpecialties() =>
            Run(async userId => Ok(new { message = "Specialties retrieved", data = await _service.GetMySpecialtiesAsync(userId) }));

        [Authorize(Roles = "Builder")]
        [HttpPut("me/specialties")]
        public Task<IActionResult> UpdateMySpecialties([FromBody] UpdateSpecialtiesRequest request) =>
            Run(async userId => Ok(new { message = "Specialties updated", data = await _service.UpdateMySpecialtiesAsync(userId, request.Specialties) }));

        // ---------------------------------------------------------------- awards

        [Authorize(Roles = "Builder")]
        [HttpGet("me/awards")]
        public Task<IActionResult> GetMyAwards() =>
            Run(async userId => Ok(new { message = "Awards retrieved", data = await _service.GetMyAwardsAsync(userId) }));

        [Authorize(Roles = "Builder")]
        [HttpPost("me/awards")]
        public Task<IActionResult> AddAward([FromBody] SaveAwardRequest request) =>
            Run(async userId => StatusCode(201, new { message = "Award added", data = await _service.AddAwardAsync(userId, request) }));

        [Authorize(Roles = "Builder")]
        [HttpPut("me/awards/{awardId:int}")]
        public Task<IActionResult> UpdateAward(int awardId, [FromBody] SaveAwardRequest request) =>
            Run(async userId => Ok(new { message = "Award updated", data = await _service.UpdateAwardAsync(userId, awardId, request) }));

        [Authorize(Roles = "Builder")]
        [HttpDelete("me/awards/{awardId:int}")]
        public Task<IActionResult> DeleteAward(int awardId) =>
            Run(async userId =>
            {
                await _service.DeleteAwardAsync(userId, awardId);
                return Ok(new { message = "Award deleted" });
            });

        // ---------------------------------------------------------------- logo

        // POST /api/builders/me/logo (multipart/form-data, field "file")
        [Authorize(Roles = "Builder")]
        [HttpPost("me/logo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public Task<IActionResult> UploadLogo(IFormFile file) =>
            Run(async userId => Ok(new
            {
                message = "Logo updated",
                data = new PhotoUploadResponse { Url = await _service.UploadLogoAsync(userId, file) }
            }));

        // ---------------------------------------------------------------- helpers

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
