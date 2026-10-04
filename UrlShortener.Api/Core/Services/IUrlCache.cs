using UrlShortener.Api.Infrastructure.Cache;

namespace UrlShortener.Api.Core.Services;

public interface IUrlCache
{
    Task<CachedUrl?> GetAsync(string shortCode);

    Task SetAsync(string shortCode, CachedUrl cachedUrl, TimeSpan expiration);

    Task RemoveAsync(string shortCode);
}
