namespace UrlShortener.Api.Infrastructure.RateLimiting;

public static class RateLimitPolicies
{
    public static readonly RateLimitOptions UrlCreate =
        new(
            PermitLimit: 10,
            Window: TimeSpan.FromMinutes(1));

    public static readonly RateLimitOptions Redirect =
        new(
            PermitLimit: 1000,
            Window: TimeSpan.FromMinutes(1));
}