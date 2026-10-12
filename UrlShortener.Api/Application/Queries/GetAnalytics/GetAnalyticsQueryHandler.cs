using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Infrastructure.Data;

namespace UrlShortener.Api.Application.Queries.GetAnalytics;

/// <summary>
/// Handles analytics queries. Uses the read DbContext — no writes, safe for a read replica.
/// </summary>
public sealed class GetAnalyticsQueryHandler
{
    private readonly ReadAppDbContext _readContext;

    public GetAnalyticsQueryHandler(ReadAppDbContext readContext)
    {
        _readContext = readContext;
    }

    public async Task<UrlAnalyticsResponse?> HandleAsync(GetAnalyticsQuery query)
    {
        var url = await _readContext.Urls
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ShortCode == query.ShortCode);

        if (url == null)
            return null;

        var totalClicks = await _readContext.UrlClicks
            .CountAsync(x => x.UrlId == url.Id);

        var firstClickedAt = await _readContext.UrlClicks
            .Where(x => x.UrlId == url.Id)
            .MinAsync(x => (DateTime?)x.ClickedAt);

        var lastClickedAt = await _readContext.UrlClicks
            .Where(x => x.UrlId == url.Id)
            .MaxAsync(x => (DateTime?)x.ClickedAt);

        return new UrlAnalyticsResponse
        {
            ShortCode = query.ShortCode,
            TotalClicks = totalClicks,
            FirstClickedAt = firstClickedAt,
            LastClickedAt = lastClickedAt
        };
    }
}
