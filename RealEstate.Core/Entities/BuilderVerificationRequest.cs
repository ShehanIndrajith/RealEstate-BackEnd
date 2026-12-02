namespace RealEstate.Core.Entities
{
    // dbo.BuilderVerificationRequests — a builder's paid request for the "Verified" badge.
    // Paying only puts the request in the admin queue; an admin decides.
    public class BuilderVerificationRequest
    {
        public int RequestID { get; set; }
        public int BuilderID { get; set; }
        public int? PaymentID { get; set; }
        public string BusinessRegistrationNo { get; set; } = string.Empty;
        public string? DocumentURL { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = VerificationStatuses.AwaitingPayment;
        public string? AdminNote { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }

        public Builder Builder { get; set; } = null!;
        public Payment? Payment { get; set; }
    }

    public static class VerificationStatuses
    {
        public const string AwaitingPayment = "AwaitingPayment";
        public const string Pending         = "Pending";     // paid, waiting for an admin
        public const string Approved        = "Approved";
        public const string Rejected        = "Rejected";    // fee refunded
        public const string Cancelled       = "Cancelled";   // checkout not completed
    }
}
