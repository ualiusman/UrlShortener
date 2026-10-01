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

        public UrlShortenerService(AppDbContext context, ShortCodeGenerator shortCodeGenerator, UrlValidator urlValidator)
        {
            _context = context;
            _shortCodeGenerator = shortCodeGenerator;
            _urlValidator = urlValidator;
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

            return new UrlLookupResult
            {
                Status = UrlLookupStatus.Found,
                Url = url
            };
        }
    }
}