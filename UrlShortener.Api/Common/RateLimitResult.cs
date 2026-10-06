namespace UrlShortener.Api.Common
{
    public record RateLimitResult(
    bool Allowed,
    long CurrentCount,
    TimeSpan RetryAfter);
}
