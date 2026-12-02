using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Contact
{
    public class SendContactMessageRequest
    {
        [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
        [Required, EmailAddress, MaxLength(200)] public string Email { get; set; } = string.Empty;
        [MaxLength(30)] public string? Phone { get; set; }
        [Required, MaxLength(100)] public string Subject { get; set; } = string.Empty;
        [Required, MinLength(10), MaxLength(3000)] public string Message { get; set; } = string.Empty;

        // Honeypot: hidden on the form. Bots fill it in, people don't.
        public string? Website { get; set; }
    }

    public class ContactMessageDto
    {
        public int MessageID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int? UserID { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? HandledAt { get; set; }
    }

    public class UpdateContactStatusRequest
    {
        [Required] public string Status { get; set; } = string.Empty;
    }
}
