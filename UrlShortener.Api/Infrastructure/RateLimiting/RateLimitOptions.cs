namespace UrlShortener.Api.Infrastructure.RateLimiting;

public record RateLimitOptions(
    int PermitLimit,
    TimeSpan Window);