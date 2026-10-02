using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services
{
    public class AnalyticsServiceTests
    {

        private readonly AppDbContext _dbContext;

        private readonly IAnalyticsService _service;

        public AnalyticsServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _dbContext = new AppDbContext(options);



            _service = new AnalyticsService(
                _dbContext);
        }

        [Fact]
        public async Task RecordClick_ShouldCreateClick()
        {
            var url = new Url
            {
                ShortCode = "abc123",
                OriginalUrl = "https://google.com",
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Urls.Add(url);
            await _dbContext.SaveChangesAsync();

            await _service.RecordClickAsync(
                url.Id,
                url.ShortCode,
                "127.0.0.1",
                "TestAgent",
                "https://google.com");

            var click = await _dbContext.UrlClicks
                .SingleAsync();

            Assert.Equal(url.Id, click.UrlId);
            Assert.Equal("abc123", click.ShortCode);
            Assert.Equal("127.0.0.1", click.IpAddress);
            Assert.Equal("TestAgent", click.UserAgent);
        }

        [Fact]
        public async Task GetAnalytics_ShouldReturnClickCount()
        {
            var url = new Url
            {
                ShortCode = "abc123",
                OriginalUrl = "https://google.com",
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Urls.Add(url);
            await _dbContext.SaveChangesAsync();

            _dbContext.UrlClicks.AddRange(
                new UrlClick
                {
                    UrlId = url.Id,
                    ShortCode = url.ShortCode,
                    ClickedAt = DateTime.UtcNow
                },
                new UrlClick
                {
                    UrlId = url.Id,
                    ShortCode = url.ShortCode,
                    ClickedAt = DateTime.UtcNow.AddMinutes(1)
                });

            await _dbContext.SaveChangesAsync();

            var result =
                await _service.GetAnalyticsAsync("abc123");

            Assert.NotNull(result);
            Assert.Equal(2, result.TotalClicks);
        }
    }
}
