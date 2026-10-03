namespace UrlShortener.Api.Jobs
{
    public sealed record RecordClickJob(
            int UrlId,
            string ShortCode,
            string? IpAddress,
            string UserAgent,
            string Referer
        );
}
