using RealEstate.Shared.DTOs.Billing;

namespace RealEstate.Core.Services
{
    // Paid "Verified Builder" review: the builder pays a review fee through Stripe, an admin
    // approves (badge) or rejects (automatic full refund). Paying never grants the badge itself.
    public interface IBuilderVerificationService
    {
        Task<MyVerificationDto> GetMyVerificationAsync(int userId);
        Task<CheckoutSessionDto> StartCheckoutAsync(int userId, StartVerificationRequest request);

        Task<List<AdminVerificationRequestDto>> GetRequestsAsync();
        Task ApproveAsync(int requestId, string? note);
        // Refunds the fee in Stripe, then marks the request rejected
        Task RejectAsync(int requestId, string? note);
    }
}
