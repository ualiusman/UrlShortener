using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Core.Models;
using UrlShortener.Api.Core.Services;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Infrastructure.Data;

namespace UrlShortener.Api.Application.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly AppDbContext _dbContext;

    public AnalyticsService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task RecordClickAsync(
        int urlId,
        string shortCode,
        string? ipAddress,
        string? userAgent,
        string? referer)
    {
        var click = new UrlClick
        {
            UrlId = urlId,
            ShortCode = shortCode,
            ClickedAt = DateTime.UtcNow,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            Referer = referer
        };

        _dbContext.UrlClicks.Add(click);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<UrlAnalyticsResponse?> GetAnalyticsAsync(string shortCode)
    {
        var url = await _dbContext.Urls
            .FirstOrDefaultAsync(x => x.ShortCode == shortCode);

        if (url == null)
            return null;

        var totalClicks = await _dbContext.UrlClicks
            .CountAsync(x => x.UrlId == url.Id);

        var firstClickedAt = await _dbContext.UrlClicks
            .Where(x => x.UrlId == url.Id)
            .MinAsync(x => (DateTime?)x.ClickedAt);

        var lastClickedAt = await _dbContext.UrlClicks
            .Where(x => x.UrlId == url.Id)
            .MaxAsync(x => (DateTime?)x.ClickedAt);

        return new UrlAnalyticsResponse
        {
            ShortCode = shortCode,
            TotalClicks = totalClicks,
            FirstClickedAt = firstClickedAt,
            LastClickedAt = lastClickedAt
        };
    }
}
