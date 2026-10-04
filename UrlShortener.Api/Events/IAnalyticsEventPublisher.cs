using UrlShortener.Api.Jobs;

namespace UrlShortener.Api.Events
{
    public interface IAnalyticsEventPublisher
    {
        Task PublishAsync(
            string topic,
            RecordClickJob job,
            CancellationToken cancellationToken = default);
    }
}
