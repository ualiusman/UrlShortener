using UrlShortener.Api.Common;
using UrlShortener.Api.Core.Models;

namespace UrlShortener.Api.Core.Services;

public interface IUrlShortenerService
{
    Task<Url> Create(string originalUrl);

    Task<UrlLookupResult> Get(string shortCode);
}
