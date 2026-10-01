using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;


namespace UrlShortener.Api.Services
{
    public class UrlShortenerService : IUrlShortenerService
    {
        private readonly AppDbContext _context;
        private readonly ShortCodeGenerator _shortCodeGenerator;

        public UrlShortenerService(AppDbContext context, ShortCodeGenerator shortCodeGenerator)
        {
            _context = context;
            _shortCodeGenerator = shortCodeGenerator;
        }

        public async Task<Url> Create(string orignalUrl)
        {
            var guid = Guid.NewGuid();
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

        public async Task<Url?> Get(string shortCode)
        {
            return await _context.Urls.FirstOrDefaultAsync(x => x.ShortCode ==  shortCode);
        }
    }
}