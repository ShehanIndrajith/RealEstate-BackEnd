using System.ComponentModel.DataAnnotations;

namespace RealEstate.Shared.DTOs.Billing
{
    // ---------------------------------------------------------------- packages

    public class PackageDto
    {
        public int PackageID { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string PackageType { get; set; } = string.Empty;   // Listing | Plan
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; } = "LKR";
        public int DurationDays { get; set; }
        public int ListingDurationDays { get; set; }
        public int? MaxListings { get; set; }                     // null = unlimited
        public int MaxFeaturedListings { get; set; }
        public List<string> Benefits { get; set; } = new();
        public bool IsPopular { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
    }

    // Admin create / update
    public class SavePackageRequest
    {
        [Required, MaxLength(30), RegularExpression("^[A-Z0-9_]+$", ErrorMessage = "Code may only contain A-Z, 0-9 and _")]
        public string Code { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
        [Required] public string PackageType { get; set; } = "Plan";
        [MaxLength(500)] public string? Description { get; set; }
        [Range(100, 10_000_000, ErrorMessage = "Price must be between LKR 100 and LKR 10,000,000")]
        public decimal Price { get; set; }
        [Range(1, 365)] public int DurationDays { get; set; } = 30;
        [Range(1, 365)] public int ListingDurationDays { get; set; } = 30;
        [Range(1, 100_000)] public int? MaxListings { get; set; }
        [Range(0, 100_000)] public int MaxFeaturedListings { get; set; }
        public List<string> Benefits { get; set; } = new();
        public bool IsPopular { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // ---------------------------------------------------------------- agent plan

    public class MyPlanDto
    {
        public bool HasActivePlan { get; set; }
        public int? AgentPackageID { get; set; }
        public string? PackageCode { get; set; }
        public string? PackageName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int DaysLeft { get; set; }
        public int? MaxListings { get; set; }
        public int ListingsUsed { get; set; }
        public int MaxFeaturedListings { get; set; }
        public int FeaturedUsed { get; set; }

        // A same-plan renewal bought before the current one ends (starts when it ends)
        public DateTime? NextPeriodStart { get; set; }

        // Pay-per-listing price, for "Pay LKR x to publish" buttons
        public decimal? SingleListingPrice { get; set; }
        public string Currency { get; set; } = "LKR";
        public int ListingDurationDays { get; set; } = 30;
    }

    public class PublishResultDto
    {
        public bool Published { get; set; }
        public bool RequiresPayment { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime? LiveUntil { get; set; }
        public decimal? Price { get; set; }
        public string Currency { get; set; } = "LKR";
    }

    public class SetFeaturedRequest
    {
        public bool IsFeatured { get; set; }
    }

    // ---------------------------------------------------------------- checkout

    public class CreateCheckoutRequest
    {
        // "Listing" (pay to publish one property) or "Package" (buy a plan)
        [Required] public string Purpose { get; set; } = string.Empty;
        public int? PropertyId { get; set; }
        public int? PackageId { get; set; }
    }

    public class CheckoutSessionDto
    {
        public int PaymentID { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public string CheckoutUrl { get; set; } = string.Empty;
    }

    public class CheckoutStatusDto
    {
        public int PaymentID { get; set; }
        public string Status { get; set; } = string.Empty;        // Pending | Success | Failed
        public string Purpose { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "LKR";
        public int? PropertyID { get; set; }
        public string? PropertyTitle { get; set; }
        public DateTime? ListingLiveUntil { get; set; }
        public string? PackageName { get; set; }
        public DateTime? PlanStart { get; set; }
        public DateTime? PlanEnd { get; set; }
    }

    // ---------------------------------------------------------------- history

    public class PaymentHistoryItemDto
    {
        public int PaymentID { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "LKR";
        public string Status { get; set; } = string.Empty;
        public string? TransactionID { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PaidAt { get; set; }
    }

    public class AdminPaymentListItemDto : PaymentHistoryItemDto
    {
        public int UserID { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
    }

    public class AdminPaymentsSummaryDto
    {
        public decimal TotalRevenue { get; set; }
        public decimal RevenueThisMonth { get; set; }
        public int SuccessfulPayments { get; set; }
        public int ActivePlans { get; set; }
        public string Currency { get; set; } = "LKR";
        public List<AdminPaymentListItemDto> Payments { get; set; } = new();
    }
    // ------------------------------------------------------------ builder verification

    public class StartVerificationRequest
    {
        [Required, MaxLength(50)] public string BusinessRegistrationNo { get; set; } = string.Empty;
        [MaxLength(500), Url] public string? DocumentURL { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
    }

    public class VerificationRequestDto
    {
        public int RequestID { get; set; }
        public string Status { get; set; } = string.Empty;   // AwaitingPayment | Pending | Approved | Rejected | Cancelled
        public string BusinessRegistrationNo { get; set; } = string.Empty;
        public string? DocumentURL { get; set; }
        public string? Notes { get; set; }
        public string? AdminNote { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public decimal? AmountPaid { get; set; }
        public string? PaymentStatus { get; set; }            // Success | Refunded | ...
    }

    public class MyVerificationDto
    {
        public bool IsVerified { get; set; }
        public bool CanApply { get; set; }
        public decimal? Price { get; set; }
        public string Currency { get; set; } = "LKR";
        public VerificationRequestDto? LatestRequest { get; set; }
    }

    public class AdminVerificationRequestDto : VerificationRequestDto
    {
        public int BuilderID { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? BuilderEmail { get; set; }
        public string? ContactPhone { get; set; }
        public string? WebsiteURL { get; set; }
        public string? Location { get; set; }
        public int? EstablishedYear { get; set; }
        public bool BuilderIsVerified { get; set; }
    }

    public class ReviewVerificationRequest
    {
        [MaxLength(500)] public string? Note { get; set; }
    }
}
