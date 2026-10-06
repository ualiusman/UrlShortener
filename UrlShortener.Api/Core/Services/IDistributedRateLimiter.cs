using UrlShortener.Api.Common;
using UrlShortener.Api.Infrastructure.RateLimiting;

namespace UrlShortener.Api.Core.Services
{
    public interface IDistributedRateLimiter
    {

        Task<RateLimitResult> CheckAsync(
        string key,
        RateLimitOptions options);
    }
}
