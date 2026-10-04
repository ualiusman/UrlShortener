namespace UrlShortener.Api.Core.Models;

public class UrlClick
{
    public long Id { get; set; }

    public int UrlId { get; set; }

    public string ShortCode { get; set; } = string.Empty;

    public DateTime ClickedAt { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public string? Referer { get; set; }

    public Url Url { get; set; } = null!;
}
