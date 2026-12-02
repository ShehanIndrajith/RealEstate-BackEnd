namespace RealEstate.Core.Entities
{
    // dbo.ContactMessages — messages sent from the public Contact page
    public class ContactMessage
    {
        public int MessageID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = ContactMessageStatuses.New;
        public int? UserID { get; set; }               // set when the sender was logged in
        public string? IpAddress { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? HandledAt { get; set; }
    }

    public static class ContactMessageStatuses
    {
        public const string New     = "New";
        public const string Read    = "Read";
        public const string Replied = "Replied";
        public static readonly string[] All = { New, Read, Replied };
    }

    public static class ContactSubjects
    {
        public static readonly string[] All =
        {
            "General question", "Buying a property", "Renting a property", "Listing my property",
            "Agent or builder account", "Payments & plans", "Report a problem", "Other"
        };
    }
}
