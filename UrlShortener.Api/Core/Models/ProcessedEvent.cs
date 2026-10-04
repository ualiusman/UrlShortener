namespace UrlShortener.Api.Core.Models;

public class ProcessedEvent
{
    public Guid EventId { get; set; }

    public DateTime ProcessedAtUtc { get; set; }
}
