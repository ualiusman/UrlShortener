using UrlShortener.Api.Core.Models;

namespace UrlShortener.Api.Common;

public enum UrlLookupStatus
{
    Found,
    NotFound,
    Expired
}

public class UrlLookupResult
{
    public UrlLookupStatus Status { get; set; }

    public Url? Url { get; set; }
}
