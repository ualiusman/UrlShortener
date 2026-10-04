namespace UrlShortener.Api.Infrastructure.Cache;

public class CachedUrl
{
    public int Id { get; set; }

    public string ShortCode { get; set; } = string.Empty;

    public string OriginalUrl { get; set; } = string.Empty;
}
