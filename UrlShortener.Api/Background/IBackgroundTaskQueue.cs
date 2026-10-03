using UrlShortener.Api.Jobs;

namespace UrlShortener.Api.Background;

public interface IBackgroundTaskQueue
{
    ValueTask QueueAsync(
        RecordClickJob job,
        CancellationToken cancellationToken = default);

    ValueTask<RecordClickJob> DequeueAsync(
        CancellationToken cancellationToken);
}