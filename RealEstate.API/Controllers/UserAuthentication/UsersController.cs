using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.User;
using System.Security.Claims;

namespace RealEstate.API.Controllers.UserAuthentication
{
    [ApiController]
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromForm] CreateUserRequest request)
        {
            try
            {
                await _userService.RegisterUserAsync(request);
                return Ok(new { message = "User registered successfully" });
            }
            catch (InvalidOperationException ex)
            {
                // e.g. email already registered
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                // e.g. invalid role
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var result = await _userService.LoginAsync(request);
                return Ok(result);
            }
            catch (Exception)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                var user = await _userService.GetCurrentUserAsync(userId.Value);
                return Ok(user);
            }
            catch (KeyNotFoundException)
            {
                return Unauthorized(new { message = "User not found or inactive" });
            }
        }

        [Authorize]
        [HttpGet("me/details")]
        public async Task<IActionResult> GetMyDetails()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            var user = await _userService.GetUserWithDetailsAsync(userId.Value);

            if (user == null)
                return NotFound(new { message = "User not found" });

            var userDto = new UserDetailsDto
            {
                UserID = user.UserID,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                WhatsAppNumber = user.WhatsAppNumber,
                Role = user.Role,
                IsVerified = user.IsVerified,
                ProfilePictureURL = user.ProfilePictureURL,
                Agent = user.Agent != null ? new AgentDto
                {
                    AgentID = user.Agent.AgentID,
                    Bio = user.Agent.Bio,
                    Location = user.Agent.Location,
                    ExperienceYears = user.Agent.ExperienceYears,
                    IsVerified = user.Agent.IsVerified,
                    Stats = user.Agent.AgentStats != null ? new AgentStatsDto
                    {
                        TotalPropertyListed = user.Agent.AgentStats.TotalPropertiesListed,
                        TotalSales = user.Agent.AgentStats.TotalSales,
                        AvgRating = user.Agent.AgentStats.AvgRating,
                        YearsExperience = user.Agent.AgentStats.YearsExperience
                    } : null,
                    Expertise = user.Agent.AgentExpertise?.Select(e => new AgentExpertiseDto
                    {
                        Name = e.Name
                    }).ToList()
                } : null,
                Builder = user.Builder != null ? new BuilderDto
                {
                    BuilderID = user.Builder.BuilderID,
                    CompanyName = user.Builder.CompanyName,
                    Description = user.Builder.Description,
                    Location = user.Builder.Location,
                    Address = user.Builder.Address,
                    LogoURL = user.Builder.LogoURL,
                    EstablishedYear = user.Builder.EstablishedYear,
                    ContactEmail = user.Builder.ContactEmail,
                    ContactPhone = user.Builder.ContactPhone,
                    WebsiteURL = user.Builder.WebsiteURL,
                    IsVerified = user.Builder.IsVerified,
                    Stats = user.Builder.BuilderStats != null ? new BuilderStatsDto
                    {
                        TotalProjects = user.Builder.BuilderStats.TotalProjects,
                        Completed = user.Builder.BuilderStats.Completed,
                        Ongoing = user.Builder.BuilderStats.Ongoing,
                        AvgRating = user.Builder.BuilderStats.AvgRating,
                        TotalSales = user.Builder.BuilderStats.TotalSales
                    } : null
                } : null
            };

            return Ok(userDto);
        }

        [Authorize]
        [HttpPatch("{userId:int}")]
        public async Task<IActionResult> UpdateUserProfile(
        int userId,
        [FromBody] UpdateUserProfileRequest request)
        {
            // Users may only edit their own profile (admins may edit anyone)
            var callerId = GetUserIdFromClaims();
            if (callerId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });
            if (callerId.Value != userId && !User.IsInRole("Admin"))
                return Forbid();

            try
            {
                await _userService.UpdateUserProfileAsync(userId, request);
                return Ok(new { message = "Profile updated successfully" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        // Self-service account deletion (used by the Delete Agent / Delete Builder modals)
        [Authorize]
        [HttpDelete("{userId:int}")]
        public async Task<IActionResult> DeleteAccount(int userId)
        {
            var callerId = GetUserIdFromClaims();
            if (callerId == null)
                return Unauthorized(new { message = "Invalid or missing token claims" });
            if (callerId.Value != userId)
                return Forbid();
            if (User.IsInRole("Admin"))
                return BadRequest(new { message = "Admin accounts cannot be deleted from here" });

            var deleted = await _userService.DeleteUserAsync(userId);
            if (!deleted)
                return NotFound(new { message = "User not found" });

            return Ok(new { message = "Account deleted successfully" });
        }

        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var id))
                return null;
            return id;
        }


    }
}
