using UrlShortener.Api.Core.Services;
using UrlShortener.Api.Infrastructure.RateLimiting;

namespace UrlShortener.Api.Middleware
{
    public class RedisRateLimitMiddleware
    {
        private readonly RequestDelegate _next;

        public RedisRateLimitMiddleware(
            RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(
            HttpContext context,
            IDistributedRateLimiter rateLimiter)
        {
            var endpoint = context.GetEndpoint();

            var attribute =
                endpoint?
                    .Metadata
                    .GetMetadata<RedisRateLimitAttribute>();

            // Endpoint does not have a rate-limit policy.
            if (attribute is null)
            {
                await _next(context);
                return;
            }

            var policy =
                GetPolicy(attribute.PolicyName);

            var clientIdentifier =
                GetClientIdentifier(context);

            var key =
                $"{attribute.PolicyName}:{clientIdentifier}";

            var result =
                await rateLimiter.CheckAsync(
                    key,
                    policy);

            if (!result.Allowed)
            {
                context.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;

                context.Response.ContentType =
                    "application/json";

                context.Response.Headers.RetryAfter =
                    Math.Max(
                        1,
                        (int)result.RetryAfter.TotalSeconds)
                    .ToString();

                await context.Response.WriteAsJsonAsync(
                    new
                    {
                        error = "RateLimitExceeded",
                        message =
                            "Too many requests. Please try again later."
                    });

                return;
            }

            await _next(context);
        }

        private static RateLimitOptions GetPolicy(
            string policyName)
        {
            return policyName switch
            {
                "url-create" =>
                    RateLimitPolicies.UrlCreate,

                "redirect" =>
                    RateLimitPolicies.Redirect,

                _ => throw new InvalidOperationException(
                    $"Unknown rate limit policy: {policyName}")
            };
        }

        private static string GetClientIdentifier(
            HttpContext context)
        {
            var ip =
                context.Connection.RemoteIpAddress;

            if (ip is null)
            {
                return "unknown";
            }

            return ip.ToString();
        }
    }
}
