using UrlShortener.Api.Common;

namespace UrlShortener.Api.Infrastructure.Messaging.Publisher;

public interface IAnalyticsEventPublisher
{
    Task PublishAsync(
        string topic,
        RecordClickJob job,
        CancellationToken cancellationToken = default);
}
