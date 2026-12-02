using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using RealEstate.Core.Entities;
using RealEstate.Core.Interfaces;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Repositories;
using RealEstate.Shared.DTOs.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAgentRepository _agentRepository;
        private readonly IBuilderRepository _builderRepository;
        private readonly JwtTokenGenerator _jwtTokenGenerator;
        private readonly Cloudinary _cloudinary;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;

        // Only these roles can be self-registered. "Admin" must never be assignable from the public form.
        private static readonly string[] SelfRegisterRoles = { "Agent", "Builder" };

        public UserService(
            IUserRepository userRepository,IAgentRepository agentRepository,
            Cloudinary cloudinary, JwtTokenGenerator jwtTokenGenerator, IBuilderRepository builderRepository,
            IConfiguration configuration)
        {
            _configuration = configuration;
            _userRepository = userRepository;
            _agentRepository = agentRepository;
            _cloudinary = cloudinary;
            _passwordHasher = new PasswordHasher<User>();
            _jwtTokenGenerator = jwtTokenGenerator;
            _builderRepository = builderRepository;
        }

        public async Task RegisterUserAsync(CreateUserRequest request)
        {
            // Normalise + validate role (prevents registering as Admin)
            var role = SelfRegisterRoles.FirstOrDefault(r =>
                string.Equals(r, request.Role?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (role == null)
                throw new ArgumentException("Invalid role. Allowed values: Agent, Builder");
            request.Role = role;
            request.Email = request.Email.Trim();

            // Check existing user
            var existingUser = await _userRepository.GetByEmailAsync(request.Email);
            if (existingUser != null)
                throw new InvalidOperationException("Email already exists");

            string? imageUrl = null;

            // Upload image
            if (request.ProfileImage != null)
            {
                using var stream = request.ProfileImage.OpenReadStream();

                var uploadParams = new ImageUploadParams
                {
                    File = new FileDescription(request.ProfileImage.FileName, stream),
                    Folder = "users/profile-pictures"
                };

                var uploadResult = await _cloudinary.UploadAsync(uploadParams);
                if (uploadResult.Error != null || uploadResult.SecureUrl == null)
                    throw new ArgumentException("Profile image upload failed: " + (uploadResult.Error?.Message ?? "unknown error"));
                imageUrl = uploadResult.SecureUrl.ToString();
            }

            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                Role = request.Role,
                PhoneNumber = request.PhoneNumber,
                ProfilePictureURL = imageUrl,
                IsVerified = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

            await _userRepository.AddAsync(user);

            // 🔥 Role-based creation
            if (request.Role == "Agent")
            {
                var agent = new Agent
                {
                    User = user, // EF will set UserID automatically
                    IsVerified = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _agentRepository.AddAsync(agent);
            }
            else if (request.Role == "Builder")
            {
                var builder = new Builder
                {
                    User = user,
                    IsVerified = false,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _builderRepository.AddAsync(builder);
            }

            // ✅ One transaction, one SaveChanges
            await _userRepository.SaveChangesAsync();
        }


        public async Task<LoginResponse> LoginAsync(LoginRequest request)
        {
            var user = await _userRepository.GetByEmailAsync(request.Email?.Trim() ?? string.Empty);

            if (user == null || !user.IsActive)
                throw new Exception("Invalid credentials");

            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
            );

            if (result == PasswordVerificationResult.Failed)
                throw new Exception("Invalid credentials");

            // Roles must be spelled exactly "Admin" / "Agent" / "Builder": [Authorize(Roles = ...)] and the
            // client compare case-sensitively, but the DB CHECK constraint also lets "agent" or "Agent "
            // through (SQL Server ignores case and trailing spaces). Normalise it and save it back.
            var canonicalRole = new[] { "Admin", "Agent", "Builder" }
                .FirstOrDefault(r => string.Equals(r, user.Role?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (canonicalRole != null && canonicalRole != user.Role)
                user.Role = canonicalRole;

            user.LastLoginAt = DateTime.UtcNow;
            await _userRepository.SaveChangesAsync();

            var token = _jwtTokenGenerator.GenerateToken(user);

            return new LoginResponse
            {
                UserID = user.UserID,
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddMinutes(
                    double.TryParse(_configuration["Jwt:DurationInMinutes"], out var mins) ? mins : 60),
                Role = user.Role,
                FullName = user.FullName
            };
        }

        public async Task<CurrentUserResponse> GetCurrentUserAsync(int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null || !user.IsActive)
                throw new KeyNotFoundException("User not found");

            return new CurrentUserResponse
            {
                UserID = user.UserID,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                PhoneNumber = user.PhoneNumber,
                ProfilePictureURL = user.ProfilePictureURL,
                IsVerified = user.IsVerified
            };
        }

        public async Task<User> GetUserWithDetailsAsync(int userId)
        {
            return await _userRepository.GetUserWithDetailsAsync(userId);
        }

        public async Task UpdateUserProfileAsync(int userId, UpdateUserProfileRequest request)
        {
            var user = await _userRepository.GetUserForProfileUpdateAsync(userId);
            if (user == null)
                throw new KeyNotFoundException("User not found");

            // Update allowed User fields
           
                user.FullName = request.FullName;

                user.PhoneNumber = request.PhoneNumber;
                user.WhatsAppNumber = request.WhatsAppNumber;
                user.ProfilePictureURL = request.ProfilePictureURL;
            user.UpdatedAt = DateTime.UtcNow;

            // Update Agent if exists
            if (user.Agent != null)
            {
                
                    user.Agent.Bio = request.Bio;

                
                    user.Agent.Location = request.Location;

                
                    user.Agent.ExperienceYears = request.ExperienceYears;

                
                // NationalRanking isn't on the edit form; only overwrite when explicitly sent
                if (request.NationalRanking != null)
                    user.Agent.NationalRanking = request.NationalRanking;
                user.Agent.UpdatedAt = DateTime.UtcNow;

                // Handle Expertises: the form sends the full list, so sync it
                // (adds new tags AND removes ones the user deleted)
                if (request.Expertises != null)
                {
                    await _agentRepository.SyncAgentExpertisesAsync(
                        user.Agent.AgentID,
                        request.Expertises
                    );
                }
            }

            // Update Builder if exists
            if (user.Builder != null)
            {
                user.Builder.CompanyName = request.CompanyName;
                user.Builder.Description = request.Description;
                user.Builder.Location = request.Location;
                user.Builder.Address = request.Address;
                user.Builder.LogoURL = request.LogoURL;
                user.Builder.EstablishedYear = request.EstablishedYear;
                user.Builder.ContactEmail = request.ContactEmail;
                user.Builder.ContactPhone = request.ContactPhone;
                user.Builder.WebsiteURL = request.WebsiteURL;
                user.Builder.UpdatedAt = DateTime.UtcNow;
            }

            await _userRepository.UpdateAsync(user);
        }

        public Task<bool> DeleteUserAsync(int userId)
        {
            return _userRepository.DeleteUserAsync(userId);
        }
    }
}
