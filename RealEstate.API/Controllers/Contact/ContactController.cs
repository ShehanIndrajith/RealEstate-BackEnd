using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RealEstate.Core.Entities;
using RealEstate.Infrastructure;
using RealEstate.Shared.DTOs.Contact;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Contact
{
    // POST /api/contact — public Contact page form
    [ApiController]
    [Route("api/contact")]
    public class ContactController : ControllerBase
    {
        // Behind Docker every visitor can share one IP, so the IP limit is generous and a
        // tighter limit applies per email address.
        private const int MaxPerIp = 20;
        private const int MaxPerEmail = 3;
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

        private readonly RealEstateDbContext _context;
        private readonly IMemoryCache _cache;

        public ContactController(RealEstateDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        [HttpGet("subjects")]
        public IActionResult GetSubjects() => Ok(new { data = ContactSubjects.All });

        [HttpPost]
        public async Task<IActionResult> Send([FromBody] SendContactMessageRequest request)
        {
            // Bots fill the hidden field: pretend it worked, store nothing
            if (!string.IsNullOrWhiteSpace(request.Website))
                return Ok(new { message = "Thanks! We'll get back to you soon." });

            var subject = ContactSubjects.All.FirstOrDefault(s =>
                string.Equals(s, request.Subject?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (subject == null)
                return BadRequest(new { message = "Please choose a subject from the list." });

            // Simple limits so the form can't be used to flood the inbox
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (!TryCount($"contact-rate-ip:{ip}", MaxPerIp) ||
                !TryCount($"contact-rate-email:{request.Email.Trim().ToLowerInvariant()}", MaxPerEmail))
                return StatusCode(429, new { message = "You've sent several messages already. Please try again in a few minutes." });

            int? userId = null;
            var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (claim != null && int.TryParse(claim.Value, out var uid)) userId = uid;

            _context.ContactMessages.Add(new ContactMessage
            {
                Name      = request.Name.Trim(),
                Email     = request.Email.Trim(),
                Phone     = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                Subject   = subject,
                Message   = request.Message.Trim(),
                Status    = ContactMessageStatuses.New,
                UserID    = userId,
                IpAddress = ip.Length > 45 ? ip[..45] : ip,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            return StatusCode(201, new { message = "Thanks! We'll get back to you soon." });
        }

        private bool TryCount(string key, int max)
        {
            var count = _cache.GetOrCreate(key, e => { e.AbsoluteExpirationRelativeToNow = Window; return 0; });
            if (count >= max) return false;
            _cache.Set(key, count + 1, Window);
            return true;
        }
    }

    // Admin inbox: /api/admin/contact-messages
    [ApiController]
    [Route("api/admin/contact-messages")]
    [Authorize(Roles = "Admin")]
    public class AdminContactController : ControllerBase
    {
        private readonly RealEstateDbContext _context;
        public AdminContactController(RealEstateDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var messages = await _context.ContactMessages.AsNoTracking()
                .OrderBy(m => m.Status == ContactMessageStatuses.New ? 0 : 1)
                .ThenByDescending(m => m.CreatedAt)
                .Take(500)
                .Select(m => new ContactMessageDto
                {
                    MessageID = m.MessageID,
                    Name      = m.Name,
                    Email     = m.Email,
                    Phone     = m.Phone,
                    Subject   = m.Subject,
                    Message   = m.Message,
                    Status    = m.Status,
                    UserID    = m.UserID,
                    CreatedAt = m.CreatedAt,
                    HandledAt = m.HandledAt
                })
                .ToListAsync();
            return Ok(new { message = "Contact messages", data = messages });
        }

        [HttpPatch("{messageId:int}/status")]
        public async Task<IActionResult> SetStatus(int messageId, [FromBody] UpdateContactStatusRequest request)
        {
            var status = ContactMessageStatuses.All.FirstOrDefault(s =>
                string.Equals(s, request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (status == null)
                return BadRequest(new { message = $"Status must be one of: {string.Join(", ", ContactMessageStatuses.All)}" });

            var message = await _context.ContactMessages.FirstOrDefaultAsync(m => m.MessageID == messageId);
            if (message == null) return NotFound(new { message = "Message not found" });

            message.Status = status;
            message.HandledAt = status == ContactMessageStatuses.New ? null : DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Status updated" });
        }

        [HttpDelete("{messageId:int}")]
        public async Task<IActionResult> Delete(int messageId)
        {
            var deleted = await _context.ContactMessages.Where(m => m.MessageID == messageId).ExecuteDeleteAsync();
            return deleted == 0 ? NotFound(new { message = "Message not found" }) : Ok(new { message = "Message deleted" });
        }
    }
}
