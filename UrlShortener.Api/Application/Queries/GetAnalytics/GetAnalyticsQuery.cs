namespace UrlShortener.Api.Application.Queries.GetAnalytics;

/// <summary>
/// Query to fetch click analytics for a short code. Routed to the read replica DbContext.
/// </summary>
public sealed record GetAnalyticsQuery(string ShortCode);
