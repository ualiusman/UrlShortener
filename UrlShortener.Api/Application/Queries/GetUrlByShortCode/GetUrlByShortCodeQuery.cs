using UrlShortener.Api.Common;

namespace UrlShortener.Api.Application.Queries.GetUrlByShortCode;

/// <summary>
/// Query to look up a URL by its short code. Routed to the read replica DbContext.
/// </summary>
public sealed record GetUrlByShortCodeQuery(string ShortCode);
