using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;


namespace UrlShortener.Api.Services
{
    public class UrlShortenerService : IUrlShortenerService
    {
        private readonly AppDbContext _context;

        public UrlShortenerService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Url> Create(string orignalUrl)
        {
            var guid = Guid.NewGuid();
            var shortCode = guid.ToString("N")[..6];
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