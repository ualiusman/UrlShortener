namespace UrlShortener.Api.Jobs
{
    public sealed record RecordClickJob(
            Guid EventId,
            int UrlId,
            string ShortCode,
            string? IpAddress,
            string UserAgent,
            string Referer
        );
}
