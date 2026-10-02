using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;


namespace UrlShortener.Api.Services
{
    public class UrlShortenerService : IUrlShortenerService
    {
        private readonly AppDbContext _context;
        private readonly ShortCodeGenerator _shortCodeGenerator;
        private readonly UrlValidator _urlValidator;
        private readonly IUrlCache _urlCache;

        public UrlShortenerService(AppDbContext context, ShortCodeGenerator shortCodeGenerator, UrlValidator urlValidator,IUrlCache urlCache  )
        {
            _context = context;
            _shortCodeGenerator = shortCodeGenerator;
            _urlValidator = urlValidator;
            _urlCache = urlCache;
        }

        public async Task<Url> Create(string orignalUrl)
        {

            if(!_urlValidator.IsValid(orignalUrl))
            {
                throw new ArgumentException("Invalid Url.");
            }

            string shortCode;
            do
            {
                shortCode = _shortCodeGenerator.Generate();

            } while (await _context.Urls.AnyAsync(x => x.ShortCode == shortCode));

            var url = new Url
            { 
                CreatedAt = DateTime.UtcNow,
                OriginalUrl = orignalUrl,
                ShortCode = shortCode,
                ExpiresAt= null 
            };

            _context.Urls.Add(url);
            await _context.SaveChangesAsync();
            return url;
        }

        public async Task<UrlLookupResult> Get(string shortCode)
        {

            var cachedUrl = await _urlCache.GetAsync(shortCode);

            if(cachedUrl != null)
            {
                return new UrlLookupResult
                {
                    Status = UrlLookupStatus.Found,
                    Url = new Url
                    {
                        ShortCode = shortCode,
                        OriginalUrl = cachedUrl
                    }
                };
            }

            var url = await _context.Urls.FirstOrDefaultAsync(x => x.ShortCode ==  shortCode);

            if(url == null)
            {
                return new UrlLookupResult
                {
                    Status = UrlLookupStatus.NotFound
                };
            }

            if (url.ExpiresAt.HasValue && url.ExpiresAt <= DateTime.UtcNow)
            {
                return new UrlLookupResult
                {
                    Status = UrlLookupStatus.Expired
                };
            }

            var cacheExpiration = url.ExpiresAt.HasValue ? url.ExpiresAt.Value - DateTime.UtcNow : TimeSpan.FromMinutes(30);

            await _urlCache.SetAsync(shortCode, url.OriginalUrl,cacheExpiration);

            return new UrlLookupResult
            {
                Status = UrlLookupStatus.Found,
                Url = url
            };
        }
    }
}