using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RealEstate.Core.Entities;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Payments;
using RealEstate.Shared.DTOs.Billing;

namespace RealEstate.Infrastructure.Services
{
    public class BuilderVerificationService : IBuilderVerificationService
    {
        private readonly RealEstateDbContext _context;
        private readonly StripeClient _stripe;
        private readonly ILogger<BuilderVerificationService> _logger;

        public BuilderVerificationService(RealEstateDbContext context, StripeClient stripe, ILogger<BuilderVerificationService> logger)
        {
            _context = context;
            _stripe = stripe;
            _logger = logger;
        }

        private Task<Package?> GetFeePackageAsync() =>
            _context.Packages
                .Where(p => p.IsActive && p.PackageType == PackageTypes.Verification)
                .OrderBy(p => p.SortOrder)
                .FirstOrDefaultAsync();

        private static IQueryable<VerificationRequestDto> Project(IQueryable<BuilderVerificationRequest> q) =>
            q.Select(r => new VerificationRequestDto
            {
                RequestID              = r.RequestID,
                Status                 = r.Status,
                BusinessRegistrationNo = r.BusinessRegistrationNo,
                DocumentURL            = r.DocumentURL,
                Notes                  = r.Notes,
                AdminNote              = r.AdminNote,
                CreatedAt              = r.CreatedAt,
                ReviewedAt             = r.ReviewedAt,
                AmountPaid             = r.Payment != null ? (decimal?)r.Payment.Amount : null,
                PaymentStatus          = r.Payment != null ? r.Payment.PaymentStatus : null
            });

        // =============================================================== builder

        public async Task<MyVerificationDto> GetMyVerificationAsync(int userId)
        {
            var builder = await _context.Builders.AsNoTracking()
                .Where(b => b.UserID == userId)
                .Select(b => new { b.BuilderID, b.IsVerified })
                .FirstOrDefaultAsync()
                ?? throw new KeyNotFoundException("Builder profile not found for this user");

            var fee = await GetFeePackageAsync();

            // Latest request that got past checkout (abandoned checkouts aren't interesting)
            var latest = await Project(_context.BuilderVerificationRequests.AsNoTracking()
                    .Where(r => r.BuilderID == builder.BuilderID
                                && r.Status != VerificationStatuses.AwaitingPayment
                                && r.Status != VerificationStatuses.Cancelled)
                    .OrderByDescending(r => r.CreatedAt))
                .FirstOrDefaultAsync();

            return new MyVerificationDto
            {
                IsVerified    = builder.IsVerified,
                CanApply      = !builder.IsVerified && fee != null && latest?.Status != VerificationStatuses.Pending,
                Price         = fee?.Price,
                Currency      = fee?.Currency ?? "LKR",
                LatestRequest = latest
            };
        }

        public async Task<CheckoutSessionDto> StartCheckoutAsync(int userId, StartVerificationRequest request)
        {
            var builder = await _context.Builders
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.UserID == userId)
                ?? throw new KeyNotFoundException("Builder profile not found for this user");

            if (builder.IsVerified)
                throw new ArgumentException("Your company is already verified.");
            if (await _context.BuilderVerificationRequests.AnyAsync(r =>
                    r.BuilderID == builder.BuilderID && r.Status == VerificationStatuses.Pending))
                throw new ArgumentException("Your verification request is already being reviewed.");

            var regNo = request.BusinessRegistrationNo?.Trim();
            if (string.IsNullOrEmpty(regNo))
                throw new ArgumentException("Business registration number is required.");

            var fee = await GetFeePackageAsync()
                ?? throw new InvalidOperationException("Builder verification is not available right now.");
            var now = DateTime.UtcNow;

            // An earlier checkout that was never finished is replaced by this one
            await _context.BuilderVerificationRequests
                .Where(r => r.BuilderID == builder.BuilderID && r.Status == VerificationStatuses.AwaitingPayment)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, VerificationStatuses.Cancelled));

            var payment = new Payment
            {
                UserID        = userId,
                PackageID     = fee.PackageID,
                Purpose       = PaymentPurposes.Verification,
                Amount        = fee.Price,          // from the database, never from the browser
                Currency      = fee.Currency,
                PaymentMethod = "Stripe",
                PaymentStatus = PaymentStatuses.Pending,
                Metadata      = JsonSerializer.Serialize(new { purpose = PaymentPurposes.Verification, builderId = builder.BuilderID }),
                CreatedAt     = now,
                UpdatedAt     = now
            };
            var verification = new BuilderVerificationRequest
            {
                BuilderID              = builder.BuilderID,
                Payment                = payment,
                BusinessRegistrationNo = regNo,
                DocumentURL            = string.IsNullOrWhiteSpace(request.DocumentURL) ? null : request.DocumentURL.Trim(),
                Notes                  = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                Status                 = VerificationStatuses.AwaitingPayment,
                CreatedAt              = now
            };
            _context.Payments.Add(payment);
            _context.BuilderVerificationRequests.Add(verification);
            await _context.SaveChangesAsync();

            StripeClient.CheckoutSessionResult session;
            try
            {
                session = await _stripe.CreateCheckoutSessionAsync(
                    idempotencyKey:     $"checkout-payment-{payment.PaymentID}",
                    amountMinor:        StripeClient.ToMinorUnits(fee.Price),
                    currency:           fee.Currency,
                    productName:        fee.Name,
                    productDescription: fee.Description ?? "One-time review. Full refund if not approved.",
                    successUrl:         $"{_stripe.ClientBaseUrl}/views/payment/success?session_id={{CHECKOUT_SESSION_ID}}",
                    cancelUrl:          $"{_stripe.ClientBaseUrl}/views/payment/cancel?payment_id={payment.PaymentID}",
                    customerEmail:      builder.User?.Email,
                    metadata:           new Dictionary<string, string>
                    {
                        ["payment_id"] = payment.PaymentID.ToString(),
                        ["purpose"]    = PaymentPurposes.Verification,
                        ["builder_id"] = builder.BuilderID.ToString()
                    });
            }
            catch
            {
                payment.PaymentStatus = PaymentStatuses.Failed;
                payment.UpdatedAt = DateTime.UtcNow;
                verification.Status = VerificationStatuses.Cancelled;
                await _context.SaveChangesAsync();
                throw;
            }

            payment.StripeCheckoutSessionId = session.Id;
            await _context.SaveChangesAsync();
            return new CheckoutSessionDto { PaymentID = payment.PaymentID, SessionId = session.Id, CheckoutUrl = session.Url };
        }

        // =============================================================== admin

        public async Task<List<AdminVerificationRequestDto>> GetRequestsAsync()
        {
            return await _context.BuilderVerificationRequests.AsNoTracking()
                .Where(r => r.Status != VerificationStatuses.AwaitingPayment && r.Status != VerificationStatuses.Cancelled)
                .OrderBy(r => r.Status == VerificationStatuses.Pending ? 0 : 1)   // review queue first
                .ThenByDescending(r => r.CreatedAt)
                .Take(500)
                .Select(r => new AdminVerificationRequestDto
                {
                    RequestID              = r.RequestID,
                    Status                 = r.Status,
                    BusinessRegistrationNo = r.BusinessRegistrationNo,
                    DocumentURL            = r.DocumentURL,
                    Notes                  = r.Notes,
                    AdminNote              = r.AdminNote,
                    CreatedAt              = r.CreatedAt,
                    ReviewedAt             = r.ReviewedAt,
                    AmountPaid             = r.Payment != null ? (decimal?)r.Payment.Amount : null,
                    PaymentStatus          = r.Payment != null ? r.Payment.PaymentStatus : null,
                    BuilderID              = r.BuilderID,
                    CompanyName            = r.Builder.CompanyName ?? r.Builder.User.FullName,
                    BuilderEmail           = r.Builder.ContactEmail ?? r.Builder.User.Email,
                    ContactPhone           = r.Builder.ContactPhone,
                    WebsiteURL             = r.Builder.WebsiteURL,
                    Location               = r.Builder.Location,
                    EstablishedYear        = r.Builder.EstablishedYear,
                    BuilderIsVerified      = r.Builder.IsVerified
                })
                .ToListAsync();
        }

        private async Task<BuilderVerificationRequest> GetPendingAsync(int requestId)
        {
            var request = await _context.BuilderVerificationRequests
                .Include(r => r.Builder)
                .Include(r => r.Payment)
                .FirstOrDefaultAsync(r => r.RequestID == requestId)
                ?? throw new KeyNotFoundException("Verification request not found");
            if (request.Status != VerificationStatuses.Pending)
                throw new ArgumentException($"This request has already been handled ({request.Status}).");
            return request;
        }

        public async Task ApproveAsync(int requestId, string? note)
        {
            var request = await GetPendingAsync(requestId);
            var now = DateTime.UtcNow;

            request.Status     = VerificationStatuses.Approved;
            request.AdminNote  = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            request.ReviewedAt = now;
            request.Builder.IsVerified = true;
            request.Builder.UpdatedAt  = now;
            await _context.SaveChangesAsync();
        }

        public async Task RejectAsync(int requestId, string? note)
        {
            var request = await GetPendingAsync(requestId);
            var now = DateTime.UtcNow;
            var payment = request.Payment;

            // Refund first: if Stripe fails nothing changes and the admin can try again.
            // The idempotency key makes a retry return the same refund instead of a second one.
            if (payment != null && payment.PaymentStatus == PaymentStatuses.Success)
            {
                if (string.IsNullOrEmpty(payment.StripePaymentIntentId))
                    throw new InvalidOperationException("This payment has no Stripe reference, so it can't be refunded automatically. Refund it from the Stripe Dashboard.");

                var refundId = await _stripe.CreateRefundAsync(
                    payment.StripePaymentIntentId,
                    idempotencyKey: $"refund-payment-{payment.PaymentID}",
                    reason: "Builder verification not approved");

                payment.PaymentStatus  = PaymentStatuses.Refunded;
                payment.StripeRefundId = refundId;
                payment.RefundedAt     = now;
                payment.UpdatedAt      = now;
                _logger.LogInformation("Refunded payment {PaymentId} ({RefundId}) for rejected verification {RequestId}",
                    payment.PaymentID, refundId, requestId);
            }

            request.Status     = VerificationStatuses.Rejected;
            request.AdminNote  = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            request.ReviewedAt = now;
            await _context.SaveChangesAsync();
        }
    }
}
