using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Payments;
using RealEstate.Shared.DTOs.Billing;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Billing
{
    // GET /api/packages — public price list (pricing page)
    [ApiController]
    [Route("api/packages")]
    public class PackagesController : ControllerBase
    {
        private readonly IBillingService _billing;
        public PackagesController(IBillingService billing) => _billing = billing;

        [HttpGet]
        public async Task<IActionResult> GetPackages() =>
            Ok(new { message = "Packages retrieved successfully", data = await _billing.GetPublicPackagesAsync() });
    }

    [ApiController]
    [Route("api/billing")]
    public class BillingController : ControllerBase
    {
        private readonly IBillingService _billing;
        private readonly ILogger<BillingController> _logger;

        public BillingController(IBillingService billing, ILogger<BillingController> logger)
        {
            _billing = billing;
            _logger = logger;
        }

        // GET /api/billing/me/plan — current plan, usage, pay-per-listing price
        [Authorize(Roles = "Agent")]
        [HttpGet("me/plan")]
        public Task<IActionResult> GetMyPlan() =>
            Run(async userId => Ok(new { message = "Plan retrieved", data = await _billing.GetMyPlanAsync(userId) }));

        // POST /api/billing/properties/{id}/publish — publish with the current plan, or tell the client to pay
        [Authorize(Roles = "Agent")]
        [HttpPost("properties/{propertyId:int}/publish")]
        public Task<IActionResult> Publish(int propertyId) =>
            Run(async userId =>
            {
                var result = await _billing.PublishPropertyAsync(userId, propertyId);
                return Ok(new { message = result.Message, data = result });
            });

        // PATCH /api/billing/properties/{id}/featured  { "isFeatured": true }
        [Authorize(Roles = "Agent")]
        [HttpPatch("properties/{propertyId:int}/featured")]
        public Task<IActionResult> SetFeatured(int propertyId, [FromBody] SetFeaturedRequest request) =>
            Run(async userId =>
            {
                await _billing.SetFeaturedAsync(userId, propertyId, request.IsFeatured);
                return Ok(new { message = request.IsFeatured ? "Listing is now featured" : "Listing is no longer featured" });
            });

        // POST /api/billing/checkout  { "purpose": "Listing", "propertyId": 12 } | { "purpose": "Package", "packageId": 3 }
        [Authorize(Roles = "Agent")]
        [HttpPost("checkout")]
        public Task<IActionResult> CreateCheckout([FromBody] CreateCheckoutRequest request) =>
            Run(async userId => Ok(new { message = "Checkout created", data = await _billing.CreateCheckoutAsync(userId, request) }));

        // GET /api/billing/checkout/{sessionId} — used by the payment success page
        [Authorize(Roles = "Agent,Builder")]   // builders use it after paying for verification
        [HttpGet("checkout/{sessionId}")]
        public Task<IActionResult> GetCheckoutStatus(string sessionId) =>
            Run(async userId => Ok(new { message = "Payment status", data = await _billing.GetCheckoutStatusAsync(userId, sessionId) }));

        // GET /api/billing/me/payments — payment history
        [Authorize(Roles = "Agent")]
        [HttpGet("me/payments")]
        public Task<IActionResult> GetMyPayments() =>
            Run(async userId => Ok(new { message = "Payments retrieved", data = await _billing.GetMyPaymentsAsync(userId) }));

        // POST /api/billing/webhook — called by Stripe (configure this URL in Stripe / the Stripe CLI)
        [AllowAnonymous]
        [HttpPost("webhook")]
        public async Task<IActionResult> StripeWebhook()
        {
            // Read the raw body: the signature is computed over the exact bytes Stripe sent
            using var reader = new StreamReader(Request.Body);
            var payload = await reader.ReadToEndAsync();

            bool valid;
            try
            {
                valid = await _billing.HandleStripeWebhookAsync(payload, Request.Headers["Stripe-Signature"]);
            }
            catch (Exception ex)
            {
                // A 500 makes Stripe retry later, which is what we want for transient errors
                _logger.LogError(ex, "Stripe webhook handling failed");
                return StatusCode(500);
            }

            if (!valid)
            {
                _logger.LogWarning("Rejected Stripe webhook with an invalid signature");
                return BadRequest(new { message = "Invalid signature" });
            }
            return Ok();
        }

        private async Task<IActionResult> Run(Func<int, Task<IActionResult>> action)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (claim == null || !int.TryParse(claim.Value, out var userId))
                return Unauthorized(new { message = "Invalid or missing token claims" });

            try
            {
                return await action(userId);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(503, new { message = ex.Message });
            }
            catch (StripeApiException ex)
            {
                _logger.LogError(ex, "Stripe API error");
                return StatusCode(502, new { message = ex.Message });
            }
        }
    }

    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Admin")]
    public class AdminBillingController : ControllerBase
    {
        private readonly IBillingAdminService _admin;
        public AdminBillingController(IBillingAdminService admin) => _admin = admin;

        [HttpGet("packages")]
        public async Task<IActionResult> GetPackages() =>
            Ok(new { message = "Packages retrieved", data = await _admin.GetAllPackagesAsync() });

        [HttpPost("packages")]
        public async Task<IActionResult> CreatePackage([FromBody] SavePackageRequest request)
        {
            try { return StatusCode(201, new { message = "Package created", data = await _admin.CreatePackageAsync(request) }); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPut("packages/{packageId:int}")]
        public async Task<IActionResult> UpdatePackage(int packageId, [FromBody] SavePackageRequest request)
        {
            try { return Ok(new { message = "Package updated", data = await _admin.UpdatePackageAsync(packageId, request) }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpGet("payments")]
        public async Task<IActionResult> GetPayments() =>
            Ok(new { message = "Payments retrieved", data = await _admin.GetPaymentsAsync() });
    }
}
