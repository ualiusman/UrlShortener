namespace UrlShortener.Api.Application.Commands.CreateUrl;

/// <summary>
/// Command to create a new short URL. Routed to the primary (write) DbContext.
/// </summary>
public sealed record CreateUrlCommand(string OriginalUrl);
