using UrlShortener.Api.DTOs;

namespace UrlShortener.Api.Core.Services;

public interface IAnalyticsService
{
    Task RecordClickAsync(
        int urlId,
        string shortCode,
        string? ipAddress,
        string? userAgent,
        string? referer);

    Task<UrlAnalyticsResponse?> GetAnalyticsAsync(
        string shortCode);
}
