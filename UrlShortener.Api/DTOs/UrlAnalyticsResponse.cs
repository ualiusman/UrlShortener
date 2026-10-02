namespace UrlShortener.Api.DTOs;

public class UrlAnalyticsResponse
{
    public string ShortCode { get; set; } = string.Empty;

    public long TotalClicks { get; set; }

    public DateTime? FirstClickedAt { get; set; }

    public DateTime? LastClickedAt { get; set; }
}