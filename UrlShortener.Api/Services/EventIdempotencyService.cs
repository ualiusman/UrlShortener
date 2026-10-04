using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services;

public class EventIdempotencyService
    : IEventIdempotencyService
{
    private readonly AppDbContext _dbContext;

    public EventIdempotencyService(
        AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> IsProcessedAsync(
        Guid eventId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ProcessedEvents
            .AsNoTracking()
            .AnyAsync(
                x => x.EventId == eventId,
                cancellationToken);
    }

    public async Task MarkProcessedAsync(
        Guid eventId,
        CancellationToken cancellationToken = default)
    {
        var processedEvent = new ProcessedEvent
        {
            EventId = eventId,
            ProcessedAtUtc = DateTime.UtcNow
        };

        _dbContext.ProcessedEvents.Add(
            processedEvent);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }
}
