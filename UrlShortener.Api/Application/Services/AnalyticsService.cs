using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Common;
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

    public async Task<AnalyticsEventProcessResult> ProcessClickEventAsync(RecordClickJob job, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var alreadyProcessed = await _dbContext.ProcessedEvents.AsNoTracking()
                .AnyAsync(x => x.EventId == job.EventId, cancellationToken);

            if (alreadyProcessed) 
            { 
                await transaction.RollbackAsync(cancellationToken);
                return AnalyticsEventProcessResult.AlreadyProcessed;
            }
            var click = new UrlClick 
            { 
                UrlId = job.UrlId,
                ShortCode = job.ShortCode,
                IpAddress = job.IpAddress,
                UserAgent = job.UserAgent,
                Referer = job.Referer,
                ClickedAt = DateTime.UtcNow
            }; 
            
            _dbContext.UrlClicks.Add(click);

            var processedEvent = new ProcessedEvent 
            { 
                EventId = job.EventId,
                ProcessedAtUtc = DateTime.UtcNow
            };
            
            _dbContext.ProcessedEvents.Add(processedEvent);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return AnalyticsEventProcessResult.Processed;

        }
        catch
        {

            await transaction.RollbackAsync(cancellationToken); 
            throw;
        }
    }
}
