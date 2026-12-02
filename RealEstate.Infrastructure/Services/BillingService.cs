using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RealEstate.Core.Entities;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Payments;
using RealEstate.Shared.DTOs.Billing;

namespace RealEstate.Infrastructure.Services
{
    public class BillingService : IBillingService
    {
        private const string Currency = "LKR";

        private readonly RealEstateDbContext _context;
        private readonly StripeClient _stripe;
        private readonly ILogger<BillingService> _logger;

        public BillingService(RealEstateDbContext context, StripeClient stripe, ILogger<BillingService> logger)
        {
            _context = context;
            _stripe = stripe;
            _logger = logger;
        }

        // =============================================================== helpers

        internal static PackageDto ToDto(Package p) => new()
        {
            PackageID           = p.PackageID,
            Code                = p.Code,
            Name                = p.Name,
            PackageType         = p.PackageType,
            Description         = p.Description,
            Price               = p.Price,
            Currency            = p.Currency,
            DurationDays        = p.DurationDays,
            ListingDurationDays = p.ListingDurationDays,
            MaxListings         = p.MaxListings,
            MaxFeaturedListings = p.MaxFeaturedListings,
            Benefits            = (p.Benefits ?? string.Empty)
                                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                    .ToList(),
            IsPopular           = p.IsPopular,
            SortOrder           = p.SortOrder,
            IsActive            = p.IsActive
        };

        private static bool IsLive(Property p, DateTime now) =>
            p.IsActive
            && (p.ExpiredAt == null || p.ExpiredAt > now)
            && p.Status != ListingStatuses.Pending
            && p.Status != ListingStatuses.AwaitingPayment
            && p.Status != ListingStatuses.Rejected;

        private async Task<int> GetAgentIdAsync(int userId)
        {
            var agentId = await _context.Agents
                .Where(a => a.UserID == userId)
                .Select(a => (int?)a.AgentID)
                .FirstOrDefaultAsync();
            return agentId ?? throw new KeyNotFoundException("Agent profile not found for this user");
        }

        /// <summary>The plan period that is running right now (not a future renewal).</summary>
        private Task<AgentPackage?> GetCurrentPlanAsync(int agentId, DateTime now) =>
            _context.AgentPackages
                .Include(ap => ap.Package)
                .Where(ap => ap.AgentID == agentId
                             && ap.Status == AgentPackageStatuses.Active
                             && ap.StartDate <= now
                             && ap.EndDate > now)
                .OrderByDescending(ap => ap.StartDate)
                .FirstOrDefaultAsync();

        private Task<Package?> GetSingleListingPackageAsync() =>
            _context.Packages
                .Where(p => p.IsActive && p.PackageType == PackageTypes.Listing)
                .OrderBy(p => p.SortOrder)
                .FirstOrDefaultAsync();

        private Task<int> CountListingsUnderAsync(int agentPackageId) =>
            _context.Properties.CountAsync(p => p.AgentPackageID == agentPackageId);

        private Task<int> CountFeaturedUnderAsync(int agentPackageId) =>
            _context.Properties.CountAsync(p =>
                p.AgentPackageID == agentPackageId
                && p.IsFeatured
                && p.IsActive
                && (p.ExpiredAt == null || p.ExpiredAt > DateTime.UtcNow));

        private static void Publish(Property property, int listingDays, int? agentPackageId, DateTime now)
        {
            property.Status         = ListingStatuses.Approved;
            property.IsActive       = true;
            property.ExpiredAt      = now.AddDays(listingDays);
            property.AgentPackageID = agentPackageId;
            property.IsFeatured     = false;
            property.UpdatedAt      = now;
        }

        // =============================================================== packages & plan

        public async Task<List<PackageDto>> GetPublicPackagesAsync()
        {
            var packages = await _context.Packages
                .AsNoTracking()
                .Where(p => p.IsActive && p.PackageType != PackageTypes.Verification)   // the builder fee isn't an agent package
                .OrderBy(p => p.SortOrder)
                .ToListAsync();
            return packages.Select(ToDto).ToList();
        }

        public async Task<MyPlanDto> GetMyPlanAsync(int userId)
        {
            var agentId = await GetAgentIdAsync(userId);
            var now = DateTime.UtcNow;

            // Housekeeping: periods that have ended
            await _context.AgentPackages
                .Where(ap => ap.AgentID == agentId && ap.Status == AgentPackageStatuses.Active && ap.EndDate <= now)
                .ExecuteUpdateAsync(s => s.SetProperty(ap => ap.Status, AgentPackageStatuses.Expired));

            var single = await GetSingleListingPackageAsync();
            var dto = new MyPlanDto
            {
                SingleListingPrice  = single?.Price,
                Currency            = single?.Currency ?? Currency,
                ListingDurationDays = single?.ListingDurationDays ?? 30
            };

            var plan = await GetCurrentPlanAsync(agentId, now);
            if (plan == null) return dto;

            dto.HasActivePlan       = true;
            dto.AgentPackageID      = plan.AgentPackageID;
            dto.PackageCode         = plan.Package.Code;
            dto.PackageName         = plan.Package.Name;
            dto.StartDate           = plan.StartDate;
            dto.EndDate             = plan.EndDate;
            dto.DaysLeft            = Math.Max(0, (int)Math.Ceiling((plan.EndDate - now).TotalDays));
            dto.MaxListings         = plan.Package.MaxListings;
            dto.MaxFeaturedListings = plan.Package.MaxFeaturedListings;
            dto.ListingsUsed        = await CountListingsUnderAsync(plan.AgentPackageID);
            dto.FeaturedUsed        = await CountFeaturedUnderAsync(plan.AgentPackageID);
            dto.NextPeriodStart     = await _context.AgentPackages
                .Where(ap => ap.AgentID == agentId && ap.Status == AgentPackageStatuses.Active && ap.StartDate > now)
                .OrderBy(ap => ap.StartDate)
                .Select(ap => (DateTime?)ap.StartDate)
                .FirstOrDefaultAsync();
            return dto;
        }

        // =============================================================== publishing

        public async Task<PublishResultDto> PublishPropertyAsync(int userId, int propertyId)
        {
            var agentId = await GetAgentIdAsync(userId);
            var now = DateTime.UtcNow;

            var property = await _context.Properties
                .FirstOrDefaultAsync(p => p.PropertyID == propertyId && p.AgentID == agentId)
                ?? throw new KeyNotFoundException("Property not found");

            if (property.Status == ListingStatuses.Rejected)
                throw new ArgumentException("This listing was rejected by an admin and can't be published. Please contact support.");
            if (IsLive(property, now))
                throw new ArgumentException(property.ExpiredAt.HasValue
                    ? $"This listing is already live until {property.ExpiredAt:yyyy-MM-dd}."
                    : "This listing is already live.");

            var plan = await GetCurrentPlanAsync(agentId, now);
            if (plan != null)
            {
                var used = await CountListingsUnderAsync(plan.AgentPackageID);
                if (plan.Package.MaxListings == null || used < plan.Package.MaxListings)
                {
                    Publish(property, plan.Package.ListingDurationDays, plan.AgentPackageID, now);
                    await _context.SaveChangesAsync();
                    return new PublishResultDto
                    {
                        Published = true,
                        LiveUntil = property.ExpiredAt,
                        Message   = $"Published with your {plan.Package.Name} plan. Live until {property.ExpiredAt:yyyy-MM-dd}."
                    };
                }
            }

            var single = await GetSingleListingPackageAsync()
                ?? throw new InvalidOperationException("Pay-per-listing is not available right now. Please buy a plan.");

            return new PublishResultDto
            {
                RequiresPayment = true,
                Price    = single.Price,
                Currency = single.Currency,
                Message  = plan != null
                    ? $"You've used all {plan.Package.MaxListings} listings on your {plan.Package.Name} plan. Pay {single.Currency} {single.Price:N0} to publish this one for {single.ListingDurationDays} days, or upgrade your plan."
                    : $"Pay {single.Currency} {single.Price:N0} to publish this listing for {single.ListingDurationDays} days, or buy a plan."
            };
        }

        public async Task SetFeaturedAsync(int userId, int propertyId, bool isFeatured)
        {
            var agentId = await GetAgentIdAsync(userId);
            var now = DateTime.UtcNow;

            var property = await _context.Properties
                .FirstOrDefaultAsync(p => p.PropertyID == propertyId && p.AgentID == agentId)
                ?? throw new KeyNotFoundException("Property not found");

            if (!isFeatured)
            {
                property.IsFeatured = false;
                property.UpdatedAt  = now;
                await _context.SaveChangesAsync();
                return;
            }

            if (property.IsFeatured) return;
            if (!IsLive(property, now))
                throw new ArgumentException("Only live listings can be featured.");

            var plan = await GetCurrentPlanAsync(agentId, now);
            if (plan == null || property.AgentPackageID != plan.AgentPackageID)
                throw new ArgumentException(
                    "Featured spots come with Silver, Gold and Platinum plans, for listings published under your current plan.");
            if (plan.Package.MaxFeaturedListings <= 0)
                throw new ArgumentException($"Your {plan.Package.Name} plan doesn't include featured listings.");

            var featured = await CountFeaturedUnderAsync(plan.AgentPackageID);
            if (featured >= plan.Package.MaxFeaturedListings)
                throw new ArgumentException(
                    $"Your {plan.Package.Name} plan includes {plan.Package.MaxFeaturedListings} featured listing(s) and they're all in use. Un-feature another listing first.");

            property.IsFeatured = true;
            property.UpdatedAt  = now;
            await _context.SaveChangesAsync();
        }

        // =============================================================== checkout

        public async Task<CheckoutSessionDto> CreateCheckoutAsync(int userId, CreateCheckoutRequest request)
        {
            var agentId = await GetAgentIdAsync(userId);
            var user = await _context.Users.AsNoTracking().FirstAsync(u => u.UserID == userId);
            var now = DateTime.UtcNow;

            var purpose = string.Equals(request.Purpose, PaymentPurposes.Listing, StringComparison.OrdinalIgnoreCase)
                ? PaymentPurposes.Listing
                : string.Equals(request.Purpose, PaymentPurposes.Package, StringComparison.OrdinalIgnoreCase)
                    ? PaymentPurposes.Package
                    : throw new ArgumentException("Purpose must be 'Listing' or 'Package'");

            Package package;
            Property? property = null;
            string productName, productDescription;

            if (purpose == PaymentPurposes.Listing)
            {
                if (request.PropertyId is not int propertyId)
                    throw new ArgumentException("PropertyId is required to pay for a listing");

                property = await _context.Properties.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PropertyID == propertyId && p.AgentID == agentId)
                    ?? throw new KeyNotFoundException("Property not found");
                if (property.Status == ListingStatuses.Rejected)
                    throw new ArgumentException("This listing was rejected by an admin and can't be published.");
                if (IsLive(property, now))
                    throw new ArgumentException("This listing is already live.");

                // Don't take money when the agent's plan still covers this listing
                var plan = await GetCurrentPlanAsync(agentId, now);
                if (plan != null && (plan.Package.MaxListings == null
                                     || await CountListingsUnderAsync(plan.AgentPackageID) < plan.Package.MaxListings))
                    throw new ArgumentException($"Your {plan.Package.Name} plan still has free listings. Use Publish instead.");

                package = await GetSingleListingPackageAsync()
                    ?? throw new InvalidOperationException("Pay-per-listing is not available right now.");
                productName = Truncate($"Publish listing: {property.Title}", 250);
                productDescription = $"Your property is live for {package.ListingDurationDays} days on Real Estate Web.";
            }
            else
            {
                if (request.PackageId is not int packageId)
                    throw new ArgumentException("PackageId is required to buy a plan");

                package = await _context.Packages
                    .FirstOrDefaultAsync(p => p.PackageID == packageId && p.IsActive && p.PackageType == PackageTypes.Plan)
                    ?? throw new KeyNotFoundException("Package not found");
                productName = $"{package.Name} plan ({package.DurationDays} days)";
                productDescription = package.Description ?? $"{package.Name} agent plan";
            }

            // 1) record the attempt (amount always comes from the database, never from the browser)
            var payment = new Payment
            {
                UserID        = userId,
                PropertyID    = property?.PropertyID,
                PackageID     = package.PackageID,
                Purpose       = purpose,
                Amount        = package.Price,
                Currency      = package.Currency,
                PaymentMethod = "Stripe",
                PaymentStatus = PaymentStatuses.Pending,
                Metadata      = JsonSerializer.Serialize(new { purpose, propertyId = property?.PropertyID, packageCode = package.Code }),
                CreatedAt     = now,
                UpdatedAt     = now
            };
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            // 2) create the Stripe Checkout Session
            var metadata = new Dictionary<string, string>
            {
                ["payment_id"] = payment.PaymentID.ToString(),
                ["purpose"]    = purpose,
                ["package"]    = package.Code
            };
            if (property != null) metadata["property_id"] = property.PropertyID.ToString();

            StripeClient.CheckoutSessionResult session;
            try
            {
                session = await _stripe.CreateCheckoutSessionAsync(
                    idempotencyKey:     $"checkout-payment-{payment.PaymentID}",
                    amountMinor:        StripeClient.ToMinorUnits(package.Price),
                    currency:           package.Currency,
                    productName:        productName,
                    productDescription: productDescription,
                    successUrl:         $"{_stripe.ClientBaseUrl}/views/payment/success?session_id={{CHECKOUT_SESSION_ID}}",
                    cancelUrl:          $"{_stripe.ClientBaseUrl}/views/payment/cancel?payment_id={payment.PaymentID}",
                    customerEmail:      user.Email,
                    metadata:           metadata);
            }
            catch
            {
                payment.PaymentStatus = PaymentStatuses.Failed;
                payment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                throw;
            }

            payment.StripeCheckoutSessionId = session.Id;
            await _context.SaveChangesAsync();

            return new CheckoutSessionDto { PaymentID = payment.PaymentID, SessionId = session.Id, CheckoutUrl = session.Url };
        }

        public async Task<CheckoutStatusDto> GetCheckoutStatusAsync(int userId, string sessionId)
        {
            var payment = await _context.Payments.AsNoTracking()
                .FirstOrDefaultAsync(p => p.StripeCheckoutSessionId == sessionId && p.UserID == userId)
                ?? throw new KeyNotFoundException("Payment not found");

            // If the webhook hasn't arrived yet (or isn't set up), confirm directly with Stripe.
            if (payment.PaymentStatus == PaymentStatuses.Pending)
            {
                try
                {
                    using var doc = await _stripe.GetCheckoutSessionAsync(sessionId);
                    var s = doc.RootElement;
                    if (GetString(s, "payment_status") == "paid")
                        await FulfillAsync(s);
                    else if (GetString(s, "status") == "expired")
                        await MarkFailedAsync(sessionId);
                }
                catch (StripeApiException ex)
                {
                    _logger.LogWarning(ex, "Could not confirm Checkout Session {SessionId} with Stripe", sessionId);
                }
            }

            var dto = await _context.Payments.AsNoTracking()
                .Where(p => p.PaymentID == payment.PaymentID)
                .Select(p => new CheckoutStatusDto
                {
                    PaymentID        = p.PaymentID,
                    Status           = p.PaymentStatus,
                    Purpose          = p.Purpose ?? string.Empty,
                    Amount           = p.Amount,
                    Currency         = p.Currency,
                    PropertyID       = p.PropertyID,
                    PropertyTitle    = p.Property != null ? p.Property.Title : null,
                    ListingLiveUntil = p.Property != null ? p.Property.ExpiredAt : null,
                    PackageName      = p.Package != null ? p.Package.Name : null
                })
                .FirstAsync();

            if (dto.Purpose == PaymentPurposes.Package)
            {
                var period = await _context.AgentPackages.AsNoTracking()
                    .Where(ap => ap.PaymentID == payment.PaymentID)
                    .Select(ap => new { ap.StartDate, ap.EndDate })
                    .FirstOrDefaultAsync();
                dto.PlanStart = period?.StartDate;
                dto.PlanEnd   = period?.EndDate;
            }
            return dto;
        }

        public async Task<List<PaymentHistoryItemDto>> GetMyPaymentsAsync(int userId)
        {
            return await _context.Payments.AsNoTracking()
                .Where(p => p.UserID == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PaymentHistoryItemDto
                {
                    PaymentID     = p.PaymentID,
                    Purpose       = p.Purpose ?? string.Empty,
                    Description   = p.Purpose == PaymentPurposes.Package
                                        ? (p.Package != null ? p.Package.Name + " plan" : "Plan")
                                        : p.Purpose == PaymentPurposes.Verification
                                            ? "Verified Builder review"
                                            : (p.Property != null ? "Listing: " + p.Property.Title : "Listing"),
                    Amount        = p.Amount,
                    Currency      = p.Currency,
                    Status        = p.PaymentStatus,
                    TransactionID = p.TransactionID,
                    CreatedAt     = p.CreatedAt,
                    PaidAt        = p.PaidAt
                })
                .ToListAsync();
        }

        // =============================================================== webhook

        public async Task<bool> HandleStripeWebhookAsync(string payload, string? signatureHeader)
        {
            if (!_stripe.IsValidWebhookSignature(payload, signatureHeader))
                return false;

            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;
            var type = GetString(root, "type");
            if (!root.TryGetProperty("data", out var data) || !data.TryGetProperty("object", out var session))
                return true;

            switch (type)
            {
                case "checkout.session.completed":
                case "checkout.session.async_payment_succeeded":
                    if (GetString(session, "payment_status") == "paid")
                        await FulfillAsync(session);
                    break;

                case "checkout.session.expired":
                case "checkout.session.async_payment_failed":
                    var id = GetString(session, "id");
                    if (id != null) await MarkFailedAsync(id);
                    break;
            }
            return true;
        }

        /// <summary>
        /// Marks the payment as paid and delivers what was bought. Safe to call more than once
        /// for the same session (webhook retries, the success page confirming at the same time).
        /// </summary>
        private async Task FulfillAsync(JsonElement session)
        {
            var sessionId = GetString(session, "id");
            if (sessionId == null) return;

            var payment = await _context.Payments
                .Include(p => p.Package)
                .FirstOrDefaultAsync(p => p.StripeCheckoutSessionId == sessionId);
            if (payment == null)
            {
                _logger.LogWarning("Stripe session {SessionId} doesn't match any payment", sessionId);
                return;
            }
            if (payment.PaymentStatus != PaymentStatuses.Pending) return;

            // The amount Stripe collected must match what we asked for
            var amountTotal = session.TryGetProperty("amount_total", out var at) && at.ValueKind == JsonValueKind.Number ? at.GetInt64() : -1;
            var currency = GetString(session, "currency");
            if (amountTotal != StripeClient.ToMinorUnits(payment.Amount)
                || !string.Equals(currency, payment.Currency, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError("Amount mismatch for payment {PaymentId}: Stripe {Amount} {Currency}",
                    payment.PaymentID, amountTotal, currency);
                return;
            }

            var paymentIntent = GetString(session, "payment_intent");
            var now = DateTime.UtcNow;

            await using var tx = await _context.Database.BeginTransactionAsync();

            // Claim the payment atomically so two concurrent callers can't both fulfil it
            var claimed = await _context.Payments
                .Where(p => p.PaymentID == payment.PaymentID && p.PaymentStatus == PaymentStatuses.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.PaymentStatus, PaymentStatuses.Success)
                    .SetProperty(p => p.PaidAt, (DateTime?)now)
                    .SetProperty(p => p.UpdatedAt, now)
                    .SetProperty(p => p.StripePaymentIntentId, paymentIntent)
                    .SetProperty(p => p.TransactionID, paymentIntent));
            if (claimed == 0)
            {
                await tx.RollbackAsync();
                return;
            }

            if (payment.Purpose == PaymentPurposes.Listing && payment.PropertyID is int propertyId)
            {
                var property = await _context.Properties.FirstOrDefaultAsync(p => p.PropertyID == propertyId);
                if (property != null && property.Status == ListingStatuses.Rejected)
                {
                    // Rejected while the agent was paying: keep the money recorded, don't publish
                    _logger.LogWarning("Payment {PaymentId} is for rejected property {PropertyId}; not published (refund manually in Stripe)",
                        payment.PaymentID, propertyId);
                }
                else if (property != null)
                {
                    var days = payment.Package?.ListingDurationDays ?? 30;
                    if (IsLive(property, now) && property.ExpiredAt.HasValue)
                    {
                        // Paid while already live (e.g. two tabs): extend instead of losing time
                        property.ExpiredAt = property.ExpiredAt.Value.AddDays(days);
                        property.UpdatedAt = now;
                    }
                    else
                    {
                        Publish(property, days, agentPackageId: null, now);
                    }
                }
            }
            else if (payment.Purpose == PaymentPurposes.Verification)
            {
                // Paid: the request goes into the admin review queue. The badge is only given by an admin.
                await _context.BuilderVerificationRequests
                    .Where(r => r.PaymentID == payment.PaymentID
                                && (r.Status == VerificationStatuses.AwaitingPayment || r.Status == VerificationStatuses.Cancelled))
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, VerificationStatuses.Pending));
            }
            else if (payment.Purpose == PaymentPurposes.Package && payment.Package != null)
            {
                var agentId = await GetAgentIdAsync(payment.UserID);
                var current = await GetCurrentPlanAsync(agentId, now);
                var start = now;

                if (current != null && current.PackageID == payment.Package.PackageID)
                {
                    // Renewing the same plan: the new period starts when the last one ends
                    start = await _context.AgentPackages
                        .Where(ap => ap.AgentID == agentId && ap.PackageID == current.PackageID
                                     && ap.Status == AgentPackageStatuses.Active && ap.EndDate > now)
                        .MaxAsync(ap => ap.EndDate);
                }
                else if (current != null)
                {
                    // Switching plan: the new one starts now. Listings already published stay
                    // live until their own end date.
                    var running = await _context.AgentPackages
                        .Where(ap => ap.AgentID == agentId && ap.Status == AgentPackageStatuses.Active && ap.EndDate > now)
                        .ToListAsync();
                    foreach (var ap in running)
                    {
                        ap.Status = AgentPackageStatuses.Replaced;
                        if (ap.StartDate < now) ap.EndDate = now;
                    }
                }

                _context.AgentPackages.Add(new AgentPackage
                {
                    AgentID   = agentId,
                    PackageID = payment.Package.PackageID,
                    PaymentID = payment.PaymentID,
                    StartDate = start,
                    EndDate   = start.AddDays(payment.Package.DurationDays),
                    Status    = AgentPackageStatuses.Active,
                    CreatedAt = now
                });
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            _logger.LogInformation("Payment {PaymentId} fulfilled ({Purpose})", payment.PaymentID, payment.Purpose);
        }

        private async Task MarkFailedAsync(string sessionId)
        {
            var failed = await _context.Payments
                .Where(p => p.StripeCheckoutSessionId == sessionId && p.PaymentStatus == PaymentStatuses.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.PaymentStatus, PaymentStatuses.Failed)
                    .SetProperty(p => p.UpdatedAt, DateTime.UtcNow));
            if (failed == 0) return;

            // A builder verification checkout that wasn't paid
            await _context.BuilderVerificationRequests
                .Where(r => r.Status == VerificationStatuses.AwaitingPayment
                            && r.Payment != null && r.Payment.StripeCheckoutSessionId == sessionId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, VerificationStatuses.Cancelled));
        }

        private static string? GetString(JsonElement e, string name) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
                ? v.GetString()
                : null;

        private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
    }

    public class BillingAdminService : IBillingAdminService
    {
        private readonly RealEstateDbContext _context;

        public BillingAdminService(RealEstateDbContext context)
        {
            _context = context;
        }

        public async Task<List<PackageDto>> GetAllPackagesAsync()
        {
            var packages = await _context.Packages.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync();
            return packages.Select(BillingService.ToDto).ToList();
        }

        private static void Apply(Package p, SavePackageRequest r)
        {
            var type = string.Equals(r.PackageType, PackageTypes.Listing, StringComparison.OrdinalIgnoreCase)
                ? PackageTypes.Listing
                : string.Equals(r.PackageType, PackageTypes.Plan, StringComparison.OrdinalIgnoreCase)
                    ? PackageTypes.Plan
                    : string.Equals(r.PackageType, PackageTypes.Verification, StringComparison.OrdinalIgnoreCase)
                        ? PackageTypes.Verification
                        : throw new ArgumentException("PackageType must be 'Listing', 'Plan' or 'Verification'");

            p.Code                = r.Code.Trim().ToUpperInvariant();
            p.Name                = r.Name.Trim();
            p.PackageType         = type;
            p.Description         = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
            p.Price               = Math.Round(r.Price, 2);
            p.Currency            = "LKR";
            p.DurationDays        = r.DurationDays;
            p.ListingDurationDays = r.ListingDurationDays;
            p.MaxListings         = type == PackageTypes.Listing ? 1 : type == PackageTypes.Verification ? null : r.MaxListings;
            p.MaxFeaturedListings = type == PackageTypes.Plan ? r.MaxFeaturedListings : 0;
            p.Benefits            = string.Join("\n", (r.Benefits ?? new()).Where(b => !string.IsNullOrWhiteSpace(b)).Select(b => b.Trim()));
            p.IsPopular           = r.IsPopular;
            p.SortOrder           = r.SortOrder;
            p.IsActive            = r.IsActive;
            p.UpdatedAt           = DateTime.UtcNow;
        }

        public async Task<PackageDto> CreatePackageAsync(SavePackageRequest request)
        {
            var code = request.Code.Trim().ToUpperInvariant();
            if (await _context.Packages.AnyAsync(p => p.Code == code))
                throw new ArgumentException($"A package with code {code} already exists");

            var package = new Package { CreatedAt = DateTime.UtcNow };
            Apply(package, request);
            _context.Packages.Add(package);
            await _context.SaveChangesAsync();
            return BillingService.ToDto(package);
        }

        public async Task<PackageDto> UpdatePackageAsync(int packageId, SavePackageRequest request)
        {
            var package = await _context.Packages.FirstOrDefaultAsync(p => p.PackageID == packageId)
                ?? throw new KeyNotFoundException("Package not found");

            var code = request.Code.Trim().ToUpperInvariant();
            if (await _context.Packages.AnyAsync(p => p.Code == code && p.PackageID != packageId))
                throw new ArgumentException($"A package with code {code} already exists");

            // Price changes only affect new purchases; existing periods keep what was paid for
            Apply(package, request);
            await _context.SaveChangesAsync();
            return BillingService.ToDto(package);
        }

        public async Task<AdminPaymentsSummaryDto> GetPaymentsAsync()
        {
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var paid = _context.Payments.Where(p => p.PaymentStatus == PaymentStatuses.Success);

            return new AdminPaymentsSummaryDto
            {
                TotalRevenue       = await paid.SumAsync(p => (decimal?)p.Amount) ?? 0m,
                RevenueThisMonth   = await paid.Where(p => (p.PaidAt ?? p.CreatedAt) >= monthStart).SumAsync(p => (decimal?)p.Amount) ?? 0m,
                SuccessfulPayments = await paid.CountAsync(),
                ActivePlans        = await _context.AgentPackages.CountAsync(ap =>
                                        ap.Status == AgentPackageStatuses.Active && ap.StartDate <= now && ap.EndDate > now),
                Payments = await _context.Payments.AsNoTracking()
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(500)
                    .Select(p => new AdminPaymentListItemDto
                    {
                        PaymentID     = p.PaymentID,
                        UserID        = p.UserID,
                        UserName      = p.User.FullName,
                        UserEmail     = p.User.Email,
                        Purpose       = p.Purpose ?? string.Empty,
                        Description   = p.Purpose == PaymentPurposes.Package
                                            ? (p.Package != null ? p.Package.Name + " plan" : "Plan")
                                            : p.Purpose == PaymentPurposes.Verification
                                                ? "Verified Builder review"
                                                : (p.Property != null ? "Listing: " + p.Property.Title : "Listing"),
                        Amount        = p.Amount,
                        Currency      = p.Currency,
                        Status        = p.PaymentStatus,
                        TransactionID = p.TransactionID,
                        CreatedAt     = p.CreatedAt,
                        PaidAt        = p.PaidAt
                    })
                    .ToListAsync()
            };
        }
    }
}
