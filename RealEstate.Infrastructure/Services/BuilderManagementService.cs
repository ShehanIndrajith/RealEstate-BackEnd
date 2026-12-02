using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using RealEstate.Core.Entities;
using RealEstate.Core.Services;
using RealEstate.Shared.DTOs.Builder;
using RealEstate.Shared.DTOs.Common;

namespace RealEstate.Infrastructure.Services
{
    public class BuilderManagementService : IBuilderManagementService
    {
        private readonly RealEstateDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public BuilderManagementService(RealEstateDbContext context, ICloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        // ---------------------------------------------------------------- helpers

        private async Task<int> GetBuilderIdAsync(int userId)
        {
            var builderId = await _context.Builders
                .Where(b => b.UserID == userId)
                .Select(b => (int?)b.BuilderID)
                .FirstOrDefaultAsync();
            return builderId ?? throw new KeyNotFoundException("Builder profile not found for this user");
        }

        // UI vocabulary <-> CHK_BuilderProjects_Status ('planned','ongoing','completed','paused')
        private static string ToDbStatus(string? uiStatus) => (uiStatus ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "upcoming" or "planned" => "planned",
            "ongoing"               => "ongoing",
            "completed"             => "completed",
            "paused"                => "paused",
            _ => throw new ArgumentException("Invalid Status. Allowed values: Ongoing, Completed, Upcoming, Paused")
        };

        private static string? ToDisplayStatus(string? dbStatus) => dbStatus?.Trim().ToLowerInvariant() switch
        {
            "planned" or "upcoming" => "Upcoming",
            "ongoing"               => "Ongoing",
            "completed"             => "Completed",
            "paused"                => "Paused",
            _ => dbStatus
        };

        private static string? Clean(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // ---------------------------------------------------------------- projects

        public async Task<BuilderProjectEditDto> GetMyProjectForEditAsync(int userId, int projectId)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var dto = await _context.BuilderProjects
                .AsNoTracking()
                .Where(p => p.ProjectID == projectId && p.BuilderID == builderId)
                .Select(p => new BuilderProjectEditDto
                {
                    ProjectID       = p.ProjectID,
                    Title           = p.Title,
                    ProjectType     = p.ProjectType,
                    Status          = p.Status,
                    Location        = p.Location,
                    Description     = p.Description,
                    PriceRangeStart = p.PriceRangeStart,
                    PriceRangeEnd   = p.PriceRangeEnd,
                    PriceNote       = p.PriceNote,
                    UnitsTotal      = p.UnitsTotal,
                    UnitsAvailable  = p.UnitsAvailable,
                    StartDate       = p.StartDate,
                    EndDate         = p.EndDate,
                    IsFeatured      = p.IsFeatured,
                    IsActive        = p.IsActive,
                    Media = p.ProjectMedia
                        .OrderByDescending(m => m.IsHero)
                        .ThenBy(m => m.DisplayOrder)
                        .Select(m => new ProjectMediaDto
                        {
                            MediaID      = m.MediaID,
                            URL          = m.URL,
                            MediaType    = m.MediaType,
                            Caption      = m.Caption,
                            DisplayOrder = m.DisplayOrder,
                            IsHero       = m.IsHero
                        }).ToList()
                })
                .FirstOrDefaultAsync()
                ?? throw new KeyNotFoundException("Project not found");

            dto.Status = ToDisplayStatus(dto.Status);
            return dto;
        }

        public async Task<BuilderProjectEditDto> UpdateProjectAsync(int userId, int projectId, UpdateProjectRequest request)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var project = await _context.BuilderProjects
                .Include(p => p.ProjectMedia)
                .FirstOrDefaultAsync(p => p.ProjectID == projectId && p.BuilderID == builderId)
                ?? throw new KeyNotFoundException("Project not found");

            // ---- validation (before any upload, so a bad request leaves nothing behind)
            var dbStatus = ToDbStatus(request.Status);
            if (request.PriceRangeStart < 0 || request.PriceRangeEnd < 0)
                throw new ArgumentException("Prices cannot be negative");
            if (request.PriceRangeStart.HasValue && request.PriceRangeEnd.HasValue && request.PriceRangeEnd < request.PriceRangeStart)
                throw new ArgumentException("Price range end must be greater than or equal to the start");
            if (request.UnitsTotal < 0 || request.UnitsAvailable < 0)
                throw new ArgumentException("Units cannot be negative");
            if (request.UnitsTotal.HasValue && request.UnitsAvailable.HasValue && request.UnitsAvailable > request.UnitsTotal)
                throw new ArgumentException("Available units cannot exceed total units");
            if (request.StartDate.HasValue && request.EndDate.HasValue && request.EndDate < request.StartDate)
                throw new ArgumentException("End date must be on or after the start date");

            List<int> removeIds = new();
            if (!string.IsNullOrWhiteSpace(request.RemoveMediaIdsJson))
            {
                try { removeIds = JsonSerializer.Deserialize<List<int>>(request.RemoveMediaIdsJson) ?? new(); }
                catch (JsonException) { throw new ArgumentException("RemoveMediaIdsJson is not valid JSON"); }
            }
            foreach (var f in request.NewMediaFiles ?? new())
                ImageUploadRules.Validate(f);

            // ---- scalar fields (full replacement)
            project.Title           = request.Title.Trim();
            project.ProjectType     = request.ProjectType.Trim();
            project.Status          = dbStatus;
            project.Location        = request.Location.Trim();
            project.Description     = Clean(request.Description)!;
            project.PriceRangeStart = request.PriceRangeStart;
            project.PriceRangeEnd   = request.PriceRangeEnd;
            project.PriceNote       = Clean(request.PriceNote)!;
            project.UnitsTotal      = request.UnitsTotal;
            project.UnitsAvailable  = request.UnitsAvailable;
            project.StartDate       = request.StartDate;
            project.EndDate         = request.EndDate;
            project.IsFeatured      = request.IsFeatured;
            project.UpdatedAt       = DateTime.UtcNow;

            // ---- media: remove (ProjectMedia has no children; delete the rows explicitly)
            var toRemove = project.ProjectMedia.Where(m => removeIds.Contains(m.MediaID)).ToList();
            if (toRemove.Count > 0)
                _context.ProjectMedia.RemoveRange(toRemove);
            var remaining = project.ProjectMedia.Except(toRemove).ToList();

            // ---- media: choose an existing cover
            if (request.HeroMediaId.HasValue && remaining.Any(m => m.MediaID == request.HeroMediaId.Value))
                foreach (var m in remaining)
                    m.IsHero = m.MediaID == request.HeroMediaId.Value;

            // ---- media: upload new files
            var newFiles = request.NewMediaFiles ?? new();
            int nextOrder = remaining.Any() ? remaining.Max(m => m.DisplayOrder) + 1 : 1;
            for (int i = 0; i < newFiles.Count; i++)
            {
                var url = await _cloudinaryService.UploadImageAsync(newFiles[i], "projects/media");
                var isHero = request.NewHeroMediaIndex.HasValue && request.NewHeroMediaIndex.Value == i;
                if (isHero)
                    foreach (var m in remaining) m.IsHero = false;

                var media = new ProjectMedia
                {
                    ProjectID    = project.ProjectID,
                    URL          = url,
                    MediaType    = "image",   // CHK_ProjectMedia_MediaType: 'image','video'
                    DisplayOrder = nextOrder + i,
                    IsHero       = isHero,
                    UploadedAt   = DateTime.UtcNow
                };
                _context.ProjectMedia.Add(media);
                remaining.Add(media);
            }

            // ---- keep exactly one cover when there are images
            if (remaining.Count > 0 && !remaining.Any(m => m.IsHero))
                remaining.OrderBy(m => m.DisplayOrder).First().IsHero = true;

            await _context.SaveChangesAsync();

            return await GetMyProjectForEditAsync(userId, projectId);
        }

        public async Task SetProjectActiveAsync(int userId, int projectId, bool isActive)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var project = await _context.BuilderProjects
                .FirstOrDefaultAsync(p => p.ProjectID == projectId && p.BuilderID == builderId)
                ?? throw new KeyNotFoundException("Project not found");

            project.IsActive  = isActive;
            project.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // ---------------------------------------------------------------- inquiries

        public async Task<BuilderInquiryDto> UpdateInquiryStatusAsync(int userId, int inquiryId, string status)
        {
            var normalized = InquiryStatuses.Normalize(status)
                ?? throw new ArgumentException($"Invalid status. Allowed values: {string.Join(", ", InquiryStatuses.All)}");

            var builderId = await GetBuilderIdAsync(userId);

            var inquiry = await _context.BuilderContactInquiries
                .FirstOrDefaultAsync(i => i.InquiryID == inquiryId && i.BuilderID == builderId)
                ?? throw new KeyNotFoundException("Inquiry not found");

            inquiry.Status = normalized;
            if (normalized == InquiryStatuses.Responded)
                inquiry.RespondedAt ??= DateTime.UtcNow;
            else
                inquiry.RespondedAt = null;

            await _context.SaveChangesAsync();

            return new BuilderInquiryDto
            {
                InquiryID     = inquiry.InquiryID,
                BuilderID     = inquiry.BuilderID,
                InquirerName  = inquiry.Name,
                InquirerEmail = inquiry.Email,
                InquirerPhone = inquiry.Phone ?? string.Empty,
                Message       = inquiry.Message,
                Status        = inquiry.Status,
                CreatedAt     = inquiry.CreatedAt
            };
        }

        // ---------------------------------------------------------------- specialties

        public async Task<List<string>> GetAllSpecialtyNamesAsync()
        {
            return await _context.Specialties
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => s.Name)
                .ToListAsync();
        }

        public async Task<List<string>> GetMySpecialtiesAsync(int userId)
        {
            var builderId = await GetBuilderIdAsync(userId);
            return await _context.BuilderSpecialties
                .AsNoTracking()
                .Where(bs => bs.BuilderID == builderId)
                .OrderBy(bs => bs.Specialty.Name)
                .Select(bs => bs.Specialty.Name)
                .ToListAsync();
        }

        public async Task<List<string>> UpdateMySpecialtiesAsync(int userId, List<string> specialties)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var wanted = (specialties ?? new())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (wanted.Count > 20)
                throw new ArgumentException("You can add up to 20 specialties");
            if (wanted.Any(s => s.Length > 100))
                throw new ArgumentException("Each specialty must be 100 characters or fewer");

            // Look up existing lookup rows (Specialties.Name is UNIQUE; default collation is case-insensitive)
            var existing = await _context.Specialties
                .Where(s => wanted.Contains(s.Name))
                .ToListAsync();

            var now = DateTime.UtcNow;
            foreach (var name in wanted)
            {
                if (!existing.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    var created = new Specialty { Name = name, CreatedAt = now, UpdatedAt = now };
                    _context.Specialties.Add(created);
                    existing.Add(created);
                }
            }

            var current = await _context.BuilderSpecialties
                .Include(bs => bs.Specialty)
                .Where(bs => bs.BuilderID == builderId)
                .ToListAsync();

            // remove the ones no longer wanted
            _context.BuilderSpecialties.RemoveRange(current.Where(bs =>
                !wanted.Contains(bs.Specialty.Name, StringComparer.OrdinalIgnoreCase)));

            // add the new ones
            foreach (var spec in existing)
            {
                if (!current.Any(bs => string.Equals(bs.Specialty.Name, spec.Name, StringComparison.OrdinalIgnoreCase)))
                    _context.BuilderSpecialties.Add(new BuilderSpecialty
                    {
                        BuilderID = builderId,
                        Specialty = spec,
                        CreatedAt = now
                    });
            }

            await _context.SaveChangesAsync();
            return await GetMySpecialtiesAsync(userId);
        }

        // ---------------------------------------------------------------- awards

        private static BuilderAwardDto ToDto(BuilderAward a) => new()
        {
            AwardID     = a.AwardID,
            Title       = a.Title,
            Year        = a.Year,
            Description = a.Description
        };

        public async Task<List<BuilderAwardDto>> GetMyAwardsAsync(int userId)
        {
            var builderId = await GetBuilderIdAsync(userId);
            return await _context.BuilderAwards
                .AsNoTracking()
                .Where(a => a.BuilderID == builderId)
                .OrderByDescending(a => a.Year)
                .ThenBy(a => a.Title)
                .Select(a => new BuilderAwardDto
                {
                    AwardID     = a.AwardID,
                    Title       = a.Title,
                    Year        = a.Year,
                    Description = a.Description
                })
                .ToListAsync();
        }

        public async Task<BuilderAwardDto> AddAwardAsync(int userId, SaveAwardRequest request)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var award = new BuilderAward
            {
                BuilderID   = builderId,
                Title       = request.Title.Trim(),
                Year        = request.Year,
                Description = Clean(request.Description)!,
                CreatedAt   = DateTime.UtcNow
            };
            _context.BuilderAwards.Add(award);
            await _context.SaveChangesAsync();
            return ToDto(award);
        }

        public async Task<BuilderAwardDto> UpdateAwardAsync(int userId, int awardId, SaveAwardRequest request)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var award = await _context.BuilderAwards
                .FirstOrDefaultAsync(a => a.AwardID == awardId && a.BuilderID == builderId)
                ?? throw new KeyNotFoundException("Award not found");

            award.Title       = request.Title.Trim();
            award.Year        = request.Year;
            award.Description = Clean(request.Description)!;
            await _context.SaveChangesAsync();
            return ToDto(award);
        }

        public async Task DeleteAwardAsync(int userId, int awardId)
        {
            var builderId = await GetBuilderIdAsync(userId);

            var award = await _context.BuilderAwards
                .FirstOrDefaultAsync(a => a.AwardID == awardId && a.BuilderID == builderId)
                ?? throw new KeyNotFoundException("Award not found");

            _context.BuilderAwards.Remove(award);
            await _context.SaveChangesAsync();
        }

        // ---------------------------------------------------------------- logo

        public async Task<string> UploadLogoAsync(int userId, IFormFile file)
        {
            ImageUploadRules.Validate(file);

            var builder = await _context.Builders
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.UserID == userId)
                ?? throw new KeyNotFoundException("Builder profile not found for this user");

            var url = await _cloudinaryService.UploadImageAsync(file, $"builders/{builder.BuilderID}/logo");

            var now = DateTime.UtcNow;
            builder.LogoURL   = url;     // Builders.LogoURL varchar(255)
            builder.UpdatedAt = now;
            if (builder.User != null)
            {
                // The builder's logo doubles as the account avatar (same as the edit-profile form)
                builder.User.ProfilePictureURL = url;
                builder.User.UpdatedAt         = now;
            }
            await _context.SaveChangesAsync();
            return url;
        }
    }
}
