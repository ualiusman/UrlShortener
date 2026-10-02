namespace UrlShortener.Api.Services
{
    public interface IUrlCache
    {
        Task<CachedUrl?> GetAsync(string shortCode);
        Task SetAsync(string shortCode, CachedUrl originalUrl, TimeSpan expiration);
        Task RemoveAsync(string shortCode);

    }
}
