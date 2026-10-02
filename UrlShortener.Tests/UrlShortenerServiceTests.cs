using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic;
using Moq;
using StackExchange.Redis;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

namespace UrlShortener.Tests;

public class UrlShortenerServiceTests
{


    private readonly AppDbContext _dbContext;
    private readonly ShortCodeGenerator _generator;
    private readonly UrlValidator _validator;
    private readonly UrlShortenerService _service;

    private readonly Mock<IUrlCache> _urlCacheMock;
    private readonly ILogger<UrlShortenerService>  _logger;

    public UrlShortenerServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new AppDbContext(options);

        _generator = new ShortCodeGenerator();
        _validator = new UrlValidator();

        _urlCacheMock = new Mock<IUrlCache>();
        _logger = Mock.Of<ILogger<UrlShortenerService>>();


        _service = new UrlShortenerService(
            _dbContext,
            _generator,
            _validator,
            _urlCacheMock.Object,
            _logger);
    }



    [Fact]
    public async Task Create_ShouldCreateShortUrl()
    {
        

        var result = await _service.Create("https://google.com");

        Assert.NotNull(result);
        Assert.NotEmpty(result.ShortCode);
        Assert.Equal("https://google.com", result.OriginalUrl);
    }

    [Fact]
    public async Task Get_ShouldReturnUrl_WhenShortCodeExists()
    {
        

        var created = await _service.Create("https://google.com");

        var result = await _service.Get(created.ShortCode);

        Assert.NotNull(result);
        Assert.Equal("https://google.com", result.Url!.OriginalUrl);
        Assert.Equal(created.ShortCode, result.Url.ShortCode);
    }

    [Fact]
    public async Task Get_ShouldReturnNull_WhenShortCodeDoesNotExist()
    {
        

        var result = await _service.Get("doesnotexist");

        Assert.Equal(UrlLookupStatus.NotFound,result.Status);
    }
    [Fact]
    public async Task Create_ShouldGenerateDifferentShortCodes()
    {
        

        var first = await _service.Create("https://google.com");
        var second = await _service.Create("https://microsoft.com");

        Assert.NotEqual(first.ShortCode, second.ShortCode);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnFound_WhenUrlExists()
    {
        

        var url = new Url
        {
            ShortCode = "abc123",
            OriginalUrl = "https://google.com",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        _dbContext.Urls.Add(url);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.Get("abc123");

        // Assert
        Assert.Equal(UrlLookupStatus.Found, result.Status);
        Assert.NotNull(result.Url);
        Assert.Equal("abc123", result.Url.ShortCode);
        Assert.Equal("https://google.com", result.Url.OriginalUrl);
    }


    [Fact]
    public async Task GetAsync_ShouldReturnNotFound_WhenUrlDoesNotExist()
    {
        

        // Act
        var result = await _service.Get("doesnotexist");

        // Assert
        Assert.Equal(UrlLookupStatus.NotFound, result.Status);
        Assert.Null(result.Url);
    }


    [Fact]
    public async Task GetAsync_ShouldReturnExpired_WhenUrlHasExpired()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new AppDbContext(options);

        var expiredUrl = new Url
        {
            ShortCode = "expired",
            OriginalUrl = "https://google.com",
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        };

        dbContext.Urls.Add(expiredUrl);
        await dbContext.SaveChangesAsync();

        var generator = new ShortCodeGenerator();
        var validator = new UrlValidator();

        var service = new UrlShortenerService(
            dbContext,
            generator,
            validator,
            _urlCacheMock.Object,
            _logger);

        // Act
        var result = await service.Get("expired");

        // Assert
        Assert.Equal(UrlLookupStatus.Expired, result.Status);
        Assert.Null( result.Url);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectInvalidUrl()
    {

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.Create("not-a-url"));
    }

    [Fact]
    public async Task GetAsync_ShouldReturnCachedUrl()
    {
        // Arrange
        var shortCode = "abc123";
        var cachedUrl = new CachedUrl
        {
            Id = 1,
            ShortCode = "abc123",
            OriginalUrl = "https://google.com"
        };

        _urlCacheMock
            .Setup(x => x.GetAsync(shortCode))
            .ReturnsAsync(cachedUrl);

        // Act
        var result = await _service.Get(shortCode);

        // Assert
        Assert.Equal(UrlLookupStatus.Found, result.Status);

        Assert.NotNull(result.Url);

        Assert.Equal(shortCode, result.Url.ShortCode);
        Assert.Equal(cachedUrl.OriginalUrl, result.Url.OriginalUrl);

        // Make sure SQL was not needed.
        Assert.Empty(_dbContext.Urls);
    }

    [Fact]
    public async Task GetAsync_ShouldQueryDatabase_WhenCacheMisses()
    {
        // Arrange
        var shortCode = "abc123";

        var cachedUrl = new CachedUrl
        {
            Id = 1,
            ShortCode = shortCode,
            OriginalUrl = "https://google.com"
        };

        var url = new Url
        {
            ShortCode = shortCode,
            OriginalUrl = cachedUrl.OriginalUrl,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        _dbContext.Urls.Add(url);
        await _dbContext.SaveChangesAsync();

        // Cache miss
        _urlCacheMock
            .Setup(x => x.GetAsync(shortCode))
            .ReturnsAsync((CachedUrl?)null);

        // Act
        var result = await _service.Get(shortCode);

        // Assert
        Assert.Equal(UrlLookupStatus.Found, result.Status);

        Assert.NotNull(result.Url);

        Assert.Equal(shortCode, result.Url.ShortCode);
        Assert.Equal(cachedUrl.OriginalUrl, result.Url.OriginalUrl);

        // Cache should have been checked once
        _urlCacheMock.Verify(
            x => x.GetAsync(shortCode),
            Times.Once);

        // Database result should have been cached
        _urlCacheMock.Verify(
            x => x.SetAsync(
                shortCode,
                It.Is<CachedUrl>(x =>
                    x.ShortCode == cachedUrl.ShortCode &&
                    x.OriginalUrl == cachedUrl.OriginalUrl),
                It.IsAny<TimeSpan>()),
            Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldCacheDatabaseResult()
    {
        // Arrange
        var shortCode = "abc123";

        var cachedUrl = new CachedUrl
        {
            Id = 1,
            ShortCode = "abc123",
            OriginalUrl = "https://google.com"
        };

        var url = new Url
        {
            ShortCode = shortCode,
            OriginalUrl = cachedUrl.OriginalUrl,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        _dbContext.Urls.Add(url);
        await _dbContext.SaveChangesAsync();

        // Cache miss
        _urlCacheMock
            .Setup(x => x.GetAsync(shortCode))
            .ReturnsAsync((CachedUrl?)null);

        // Act
        var result = await _service.Get(shortCode);

        // Assert
        Assert.Equal(UrlLookupStatus.Found, result.Status);
        Assert.NotNull(result.Url);
        Assert.Equal(cachedUrl.OriginalUrl, result.Url.OriginalUrl);

        _urlCacheMock.Verify(
            x => x.SetAsync(
                shortCode,
                It.Is<CachedUrl>(x =>
                    x.ShortCode == cachedUrl.ShortCode &&
                    x.OriginalUrl == cachedUrl.OriginalUrl),
                It.Is<TimeSpan>(expiration =>
                    expiration == TimeSpan.FromMinutes(30))),
            Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNotFound_WhenDatabaseHasNoUrl()
    {
        // Arrange
        var shortCode = "abc123";
        var cachedUrl = new CachedUrl
        {
            Id = 1,
            ShortCode = "abc123",
            OriginalUrl = "https://google.com"
        };

        _urlCacheMock
            .Setup(x => x.GetAsync(shortCode))
            .ReturnsAsync((CachedUrl?)null);

        // Act
        var result = await _service.Get(shortCode);

        // Assert
        Assert.Equal(
            UrlLookupStatus.NotFound,
            result.Status);

        Assert.Null(result.Url);

        _urlCacheMock.Verify(
            x => x.GetAsync(shortCode),
            Times.Once);

        // Nothing should be cached because the URL
        // does not exist.
        _urlCacheMock.Verify(
            x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<CachedUrl>(),
                It.IsAny<TimeSpan>()),
            Times.Never);
    }

    [Fact]
    public async Task GetAsync_ShouldUseDatabase_WhenRedisIsDown()
    {
        // Arrange
        var shortCode = "abc123";
        var originalUrl = "https://google.com";

        var url = new Url
        {
            ShortCode = shortCode,
            OriginalUrl = originalUrl,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        _dbContext.Urls.Add(url);
        await _dbContext.SaveChangesAsync();

        // Redis is down
        _urlCacheMock
            .Setup(x => x.GetAsync(shortCode))
            .ThrowsAsync(new Exception("Redis is unavailable"));

        // Also make Set fail, because Redis is still down
        _urlCacheMock
            .Setup(x => x.SetAsync(
                It.IsAny<string>(),
                It.IsAny<CachedUrl>(),
                It.IsAny<TimeSpan>()))
            .ThrowsAsync(new Exception("Redis is unavailable"));

        // Act
        var result = await _service.Get(shortCode);

        // Assert
        Assert.Equal(
            UrlLookupStatus.Found,
            result.Status);

        Assert.NotNull(result.Url);

        Assert.Equal(
            shortCode,
            result.Url.ShortCode);

        Assert.Equal(
            originalUrl,
            result.Url.OriginalUrl);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNotFound_WhenRedisIsDownAndUrlDoesNotExist()
    {
        // Arrange
        var shortCode = "missing";

        _urlCacheMock
            .Setup(x => x.GetAsync(shortCode))
            .ThrowsAsync(new Exception("Redis is unavailable"));

        // Act
        var result = await _service.Get(shortCode);

        // Assert
        Assert.Equal(
            UrlLookupStatus.NotFound,
            result.Status);

        Assert.Null(result.Url);
    }

}