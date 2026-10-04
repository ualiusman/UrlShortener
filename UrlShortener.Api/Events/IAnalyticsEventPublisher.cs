using UrlShortener.Api.Jobs;

namespace UrlShortener.Api.Events
{
    public interface IAnalyticsEventPublisher
    {
        Task PublishAsync(
            RecordClickJob job,
            CancellationToken cancellationToken = default);
    }
}
