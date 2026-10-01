
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services
{
    public interface IUrlShortenerService
    {
        Task<Url> Create(string orignalUrl);
        Task<UrlLookupResult> Get(string shortCode);
    }
}