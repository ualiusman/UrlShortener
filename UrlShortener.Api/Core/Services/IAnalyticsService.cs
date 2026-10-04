using UrlShortener.Api.Common;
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

    Task<AnalyticsEventProcessResult> ProcessClickEventAsync(RecordClickJob job, CancellationToken cancellationToken = default);

    Task<UrlAnalyticsResponse?> GetAnalyticsAsync(
        string shortCode);
}
