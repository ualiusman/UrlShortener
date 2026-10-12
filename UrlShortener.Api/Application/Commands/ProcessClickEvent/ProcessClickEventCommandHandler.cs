using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Common;
using UrlShortener.Api.Core.Models;
using UrlShortener.Api.Infrastructure.Data;

namespace UrlShortener.Api.Application.Commands.ProcessClickEvent;

/// <summary>
/// Idempotently persists a click event to the primary database.
/// Resolved directly by Kafka consumers and the background worker — no service layer in between.
/// </summary>
public sealed class ProcessClickEventCommandHandler
{
    private readonly AppDbContext _writeContext;

    public ProcessClickEventCommandHandler(AppDbContext writeContext)
    {
        _writeContext = writeContext;
    }

    public async Task<AnalyticsEventProcessResult> HandleAsync(
        ProcessClickEventCommand command,
        CancellationToken cancellationToken = default)
    {
        var job = command.Job;

        await using var transaction =
            await _writeContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Idempotency check on the primary — guarantees we see the latest commits.
            var alreadyProcessed = await _writeContext.ProcessedEvents
                .AsNoTracking()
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

            _writeContext.UrlClicks.Add(click);

            var processedEvent = new ProcessedEvent
            {
                EventId = job.EventId,
                ProcessedAtUtc = DateTime.UtcNow
            };

            _writeContext.ProcessedEvents.Add(processedEvent);

            await _writeContext.SaveChangesAsync(cancellationToken);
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
