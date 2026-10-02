namespace UrlShortener.Api.Services
{
    public interface IUrlCache
    {
        Task<string?> GetAsync(string shortCode);
        Task SetAsync(string shortCode, string originalUrl, TimeSpan expiration);
        Task RemoveAsync(string shortCode);

    }
}
