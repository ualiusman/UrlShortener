namespace UrlShortener.Api.Services
{
    public interface IEventIdempotencyService
    {
        Task<bool> IsProcessedAsync(
            Guid eventId,
            CancellationToken cancellationToken = default);

        Task MarkProcessedAsync(
            Guid eventId,
            CancellationToken cancellationToken = default);
    }

}
