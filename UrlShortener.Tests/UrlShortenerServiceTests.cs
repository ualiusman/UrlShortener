using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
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

    public UrlShortenerServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new AppDbContext(options);

        _generator = new ShortCodeGenerator();
        _validator = new UrlValidator();

        _service = new UrlShortenerService(
            _dbContext,
            _generator,
            _validator);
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
            validator);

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
}