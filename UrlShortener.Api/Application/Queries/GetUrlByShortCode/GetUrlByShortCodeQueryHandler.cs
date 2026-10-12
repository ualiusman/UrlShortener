using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Common;
using UrlShortener.Api.Core.Services;
using UrlShortener.Api.Infrastructure.Cache;
using UrlShortener.Api.Infrastructure.Data;

namespace UrlShortener.Api.Application.Queries.GetUrlByShortCode;

/// <summary>
/// Handles URL lookups. Checks Redis first, then falls back to the read DbContext.
/// No writes occur here — safe to route to a read replica.
/// </summary>
public sealed class GetUrlByShortCodeQueryHandler
{
    private readonly ReadAppDbContext _readContext;
    private readonly IUrlCache _urlCache;
    private readonly ILogger<GetUrlByShortCodeQueryHandler> _logger;

    public GetUrlByShortCodeQueryHandler(
        ReadAppDbContext readContext,
        IUrlCache urlCache,
        ILogger<GetUrlByShortCodeQueryHandler> logger)
    {
        _readContext = readContext;
        _urlCache = urlCache;
        _logger = logger;
    }

    public async Task<UrlLookupResult> HandleAsync(GetUrlByShortCodeQuery query)
    {
        // 1. Try Redis cache first
        CachedUrl? cachedUrl = null;

        try
        {
            cachedUrl = await _urlCache.GetAsync(query.ShortCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Redis unavailable while reading short code {ShortCode}. Falling back to read database.",
                query.ShortCode);
        }

        if (cachedUrl != null)
        {
            return new UrlLookupResult
            {
                Status = UrlLookupStatus.Found,
                Url = new Core.Models.Url
                {
                    Id = cachedUrl.Id,
                    ShortCode = query.ShortCode,
                    OriginalUrl = cachedUrl.OriginalUrl
                }
            };
        }

        // 2. Fall back to read replica
        var url = await _readContext.Urls
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ShortCode == query.ShortCode);

        if (url == null)
            return new UrlLookupResult { Status = UrlLookupStatus.NotFound };

        if (url.ExpiresAt.HasValue && url.ExpiresAt <= DateTime.UtcNow)
            return new UrlLookupResult { Status = UrlLookupStatus.Expired };

        // 3. Populate cache for subsequent reads
        var cacheExpiration = url.ExpiresAt.HasValue
            ? url.ExpiresAt.Value - DateTime.UtcNow
            : TimeSpan.FromMinutes(30);

        try
        {
            await _urlCache.SetAsync(
                query.ShortCode,
                new CachedUrl
                {
                    Id = url.Id,
                    ShortCode = url.ShortCode,
                    OriginalUrl = url.OriginalUrl
                },
                cacheExpiration);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Redis unavailable while caching short code {ShortCode}.",
                query.ShortCode);
        }

        return new UrlLookupResult
        {
            Status = UrlLookupStatus.Found,
            Url = url
        };
    }
}
