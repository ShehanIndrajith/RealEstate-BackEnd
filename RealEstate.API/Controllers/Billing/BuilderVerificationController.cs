using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Core.Services;
using RealEstate.Infrastructure.Payments;
using RealEstate.Shared.DTOs.Billing;
using System.Security.Claims;

namespace RealEstate.API.Controllers.Billing
{
    // Builder side: /api/builders/me/verification
    [ApiController]
    [Route("api/builders/me/verification")]
    [Authorize(Roles = "Builder")]
    public class BuilderVerificationController : ControllerBase
    {
        private readonly IBuilderVerificationService _service;
        private readonly ILogger<BuilderVerificationController> _logger;

        public BuilderVerificationController(IBuilderVerificationService service, ILogger<BuilderVerificationController> logger)
        {
            _service = service;
            _logger = logger;
        }

        // GET — badge status, review fee, latest request
        [HttpGet]
        public Task<IActionResult> Get() =>
            Run(async userId => Ok(new { message = "Verification status", data = await _service.GetMyVerificationAsync(userId) }));

        // POST /checkout — submit details and get a Stripe Checkout URL
        [HttpPost("checkout")]
        public Task<IActionResult> Checkout([FromBody] StartVerificationRequest request) =>
            Run(async userId => Ok(new { message = "Checkout created", data = await _service.StartCheckoutAsync(userId, request) }));

        private async Task<IActionResult> Run(Func<int, Task<IActionResult>> action)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (claim == null || !int.TryParse(claim.Value, out var userId))
                return Unauthorized(new { message = "Invalid or missing token claims" });
            return await VerificationErrors.Handle(() => action(userId), _logger);
        }
    }

    // Admin side: /api/admin/builder-verifications
    [ApiController]
    [Route("api/admin/builder-verifications")]
    [Authorize(Roles = "Admin")]
    public class AdminBuilderVerificationController : ControllerBase
    {
        private readonly IBuilderVerificationService _service;
        private readonly ILogger<AdminBuilderVerificationController> _logger;

        public AdminBuilderVerificationController(IBuilderVerificationService service, ILogger<AdminBuilderVerificationController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() =>
            Ok(new { message = "Verification requests", data = await _service.GetRequestsAsync() });

        [HttpPatch("{requestId:int}/approve")]
        public Task<IActionResult> Approve(int requestId, [FromBody] ReviewVerificationRequest? body) =>
            VerificationErrors.Handle(async () =>
            {
                await _service.ApproveAsync(requestId, body?.Note);
                return Ok(new { message = "Builder verified" });
            }, _logger);

        [HttpPatch("{requestId:int}/reject")]
        public Task<IActionResult> Reject(int requestId, [FromBody] ReviewVerificationRequest? body) =>
            VerificationErrors.Handle(async () =>
            {
                await _service.RejectAsync(requestId, body?.Note);
                return Ok(new { message = "Request rejected and fee refunded" });
            }, _logger);
    }

    internal static class VerificationErrors
    {
        public static async Task<IActionResult> Handle(Func<Task<IActionResult>> action, ILogger logger)
        {
            try
            {
                return await action();
            }
            catch (KeyNotFoundException ex)
            {
                return new NotFoundObjectResult(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return new BadRequestObjectResult(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return new ObjectResult(new { message = ex.Message }) { StatusCode = 503 };
            }
            catch (StripeApiException ex)
            {
                logger.LogError(ex, "Stripe API error");
                return new ObjectResult(new { message = ex.Message }) { StatusCode = 502 };
            }
        }
    }
}
