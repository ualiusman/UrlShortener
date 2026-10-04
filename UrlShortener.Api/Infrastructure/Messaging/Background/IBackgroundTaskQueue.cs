using UrlShortener.Api.Common;

namespace UrlShortener.Api.Infrastructure.Messaging.Background;

public interface IBackgroundTaskQueue
{
    ValueTask QueueAsync(
        RecordClickJob job,
        CancellationToken cancellationToken = default);

    ValueTask<RecordClickJob> DequeueAsync(
        CancellationToken cancellationToken);
}
