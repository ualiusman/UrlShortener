using UrlShortener.Api.Common;

namespace UrlShortener.Api.Application.Commands.ProcessClickEvent;

/// <summary>
/// Command to idempotently persist a click event coming from Kafka or the background worker.
/// </summary>
public sealed record ProcessClickEventCommand(RecordClickJob Job);
