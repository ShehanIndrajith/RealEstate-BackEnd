using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace RealEstate.Infrastructure.Payments
{
    /// <summary>
    /// Minimal Stripe REST client (Checkout Sessions + webhook signature check).
    /// Uses HttpClient directly so the project needs no extra NuGet package.
    /// Config section "Stripe": SecretKey (sk_test_...), WebhookSecret (whsec_...), ClientBaseUrl.
    /// </summary>
    public class StripeClient
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;

        public StripeClient(HttpClient http, IConfiguration config)
        {
            _http = http;
            _config = config;
            if (_http.BaseAddress == null)
                _http.BaseAddress = new Uri("https://api.stripe.com/");
        }

        public string ClientBaseUrl =>
            (_config["Stripe:ClientBaseUrl"] ?? "http://localhost:3000").TrimEnd('/');

        private string SecretKey
        {
            get
            {
                var key = _config["Stripe:SecretKey"];
                if (string.IsNullOrWhiteSpace(key) || !key.StartsWith("sk_"))
                    throw new InvalidOperationException(
                        "Stripe is not configured. Set Stripe:SecretKey (sk_test_...) with dotnet user-secrets.");
                return key;
            }
        }

        /// <summary>Amount in the currency's minor unit (LKR has 2 decimals: LKR 1,500.00 = 150000).</summary>
        public static long ToMinorUnits(decimal amount) =>
            (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

        public record CheckoutSessionResult(string Id, string Url);

        public async Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
            string idempotencyKey,
            long amountMinor,
            string currency,
            string productName,
            string? productDescription,
            string successUrl,
            string cancelUrl,
            string? customerEmail,
            IDictionary<string, string> metadata)
        {
            var form = new List<KeyValuePair<string, string>>
            {
                new("mode", "payment"),
                new("success_url", successUrl),
                new("cancel_url", cancelUrl),
                new("line_items[0][quantity]", "1"),
                new("line_items[0][price_data][currency]", currency.ToLowerInvariant()),
                new("line_items[0][price_data][unit_amount]", amountMinor.ToString(CultureInfo.InvariantCulture)),
                new("line_items[0][price_data][product_data][name]", productName),
                // Abandoned checkouts expire after an hour (Stripe's minimum is 30 minutes)
                new("expires_at", DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
            };
            if (!string.IsNullOrWhiteSpace(productDescription))
                form.Add(new("line_items[0][price_data][product_data][description]", productDescription));
            if (!string.IsNullOrWhiteSpace(customerEmail))
                form.Add(new("customer_email", customerEmail));
            foreach (var kv in metadata)
            {
                form.Add(new($"metadata[{kv.Key}]", kv.Value));
                form.Add(new($"payment_intent_data[metadata][{kv.Key}]", kv.Value));
            }
            if (metadata.TryGetValue("payment_id", out var paymentId))
                form.Add(new("client_reference_id", paymentId));

            using var request = new HttpRequestMessage(HttpMethod.Post, "v1/checkout/sessions")
            {
                Content = new FormUrlEncodedContent(form)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SecretKey);
            request.Headers.Add("Idempotency-Key", idempotencyKey);

            using var doc = await SendAsync(request);
            var root = doc.RootElement;
            return new CheckoutSessionResult(
                root.GetProperty("id").GetString()!,
                root.GetProperty("url").GetString()!);
        }

        /// <summary>Fetches a Checkout Session (used to confirm a payment if the webhook hasn't arrived).</summary>
        public async Task<JsonDocument> GetCheckoutSessionAsync(string sessionId)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SecretKey);
            return await SendAsync(request);
        }

        /// <summary>Refunds a payment in full. Returns the Stripe refund id (re_...).</summary>
        public async Task<string> CreateRefundAsync(string paymentIntentId, string idempotencyKey, string? reason = null)
        {
            var form = new List<KeyValuePair<string, string>> { new("payment_intent", paymentIntentId) };
            if (!string.IsNullOrWhiteSpace(reason))
                form.Add(new("metadata[reason]", reason.Length > 450 ? reason[..450] : reason));

            using var request = new HttpRequestMessage(HttpMethod.Post, "v1/refunds")
            {
                Content = new FormUrlEncodedContent(form)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SecretKey);
            request.Headers.Add("Idempotency-Key", idempotencyKey);

            using var doc = await SendAsync(request);
            return doc.RootElement.GetProperty("id").GetString()!;
        }

        private async Task<JsonDocument> SendAsync(HttpRequestMessage request)
        {
            using var response = await _http.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                string message = $"Stripe request failed ({(int)response.StatusCode})";
                try
                {
                    using var err = JsonDocument.Parse(body);
                    if (err.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m))
                        message = "Stripe: " + m.GetString();
                }
                catch (JsonException) { /* keep the generic message */ }
                throw new StripeApiException(message, (int)response.StatusCode);
            }
            return JsonDocument.Parse(body);
        }

        /// <summary>
        /// Verifies the Stripe-Signature header: HMAC-SHA256 of "{timestamp}.{payload}" with the
        /// webhook signing secret, compared against every v1 signature, within a 5-minute window.
        /// </summary>
        public bool IsValidWebhookSignature(string payload, string? signatureHeader, TimeSpan? tolerance = null)
        {
            var secret = _config["Stripe:WebhookSecret"];
            if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(signatureHeader))
                return false;

            string? timestamp = null;
            var signatures = new List<string>();
            foreach (var part in signatureHeader.Split(','))
            {
                var kv = part.Split('=', 2);
                if (kv.Length != 2) continue;
                if (kv[0].Trim() == "t") timestamp = kv[1].Trim();
                else if (kv[0].Trim() == "v1") signatures.Add(kv[1].Trim());
            }
            if (timestamp == null || signatures.Count == 0) return false;
            if (!long.TryParse(timestamp, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ts)) return false;

            var age = DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeSeconds(ts);
            if (age.Duration() > (tolerance ?? TimeSpan.FromMinutes(5))) return false;

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var expected = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));

            foreach (var sig in signatures)
            {
                byte[] given;
                try { given = Convert.FromHexString(sig); }
                catch (FormatException) { continue; }
                if (CryptographicOperations.FixedTimeEquals(expected, given)) return true;
            }
            return false;
        }
    }

    public class StripeApiException : Exception
    {
        public int StatusCode { get; }
        public StripeApiException(string message, int statusCode) : base(message) => StatusCode = statusCode;
    }
}
