using RealEstate.Shared.DTOs.Billing;

namespace RealEstate.Core.Services
{
    // Agent packages, publishing and Stripe payments.
    // Throws KeyNotFoundException (not found / not yours), ArgumentException (invalid request),
    // InvalidOperationException (not configured / not available).
    public interface IBillingService
    {
        Task<List<PackageDto>> GetPublicPackagesAsync();
        Task<MyPlanDto> GetMyPlanAsync(int userId);

        // Publishes with the agent's current plan if it has a free slot; otherwise says payment is required
        Task<PublishResultDto> PublishPropertyAsync(int userId, int propertyId);
        Task SetFeaturedAsync(int userId, int propertyId, bool isFeatured);

        Task<CheckoutSessionDto> CreateCheckoutAsync(int userId, CreateCheckoutRequest request);
        Task<CheckoutStatusDto> GetCheckoutStatusAsync(int userId, string sessionId);
        Task<List<PaymentHistoryItemDto>> GetMyPaymentsAsync(int userId);

        // Returns false when the Stripe signature is invalid
        Task<bool> HandleStripeWebhookAsync(string payload, string? signatureHeader);
    }

    public interface IBillingAdminService
    {
        Task<List<PackageDto>> GetAllPackagesAsync();
        Task<PackageDto> CreatePackageAsync(SavePackageRequest request);
        Task<PackageDto> UpdatePackageAsync(int packageId, SavePackageRequest request);
        Task<AdminPaymentsSummaryDto> GetPaymentsAsync();
    }
}
