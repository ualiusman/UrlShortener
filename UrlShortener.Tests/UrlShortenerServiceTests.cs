using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

namespace UrlShortener.Tests;

public class UrlShortenerServiceTests
{
    [Fact]
    public async Task Create_ShouldCreateShortUrl()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

        using var dbContext = new AppDbContext(options);

        var generator = new ShortCodeGenerator();

        var service = new UrlShortenerService(
            dbContext,
            generator);

        var result = await service.Create("https://google.com");

        Assert.NotNull(result);
        Assert.NotEmpty(result.ShortCode);
        Assert.Equal("https://google.com", result.OriginalUrl);
    }

    [Fact]
    public async Task Get_ShouldReturnUrl_WhenShortCodeExists()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

        using var dbContext = new AppDbContext(options);

        var generator = new ShortCodeGenerator();

        var service = new UrlShortenerService(
            dbContext,
            generator);

        var created = await service.Create("https://google.com");

        var result = await service.Get(created.ShortCode);

        Assert.NotNull(result);
        Assert.Equal("https://google.com", result.Url!.OriginalUrl);
        Assert.Equal(created.ShortCode, result.Url.ShortCode);
    }

    [Fact]
    public async Task Get_ShouldReturnNull_WhenShortCodeDoesNotExist()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

        using var dbContext = new AppDbContext(options);

        var generator = new ShortCodeGenerator();

        var service = new UrlShortenerService(
            dbContext,
            generator);

        var result = await service.Get("doesnotexist");

        Assert.Equal(UrlLookupStatus.NotFound,result.Status);
    }
    [Fact]
    public async Task Create_ShouldGenerateDifferentShortCodes()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

        using var dbContext = new AppDbContext(options);

        var generator = new ShortCodeGenerator();

        var service = new UrlShortenerService(
            dbContext,
            generator);

        var first = await service.Create("https://google.com");
        var second = await service.Create("https://microsoft.com");

        Assert.NotEqual(first.ShortCode, second.ShortCode);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnFound_WhenUrlExists()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new AppDbContext(options);

        var url = new Url
        {
            ShortCode = "abc123",
            OriginalUrl = "https://google.com",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        dbContext.Urls.Add(url);
        await dbContext.SaveChangesAsync();

        var generator = new ShortCodeGenerator();

        var service = new UrlShortenerService(
            dbContext,
            generator);

        // Act
        var result = await service.Get("abc123");

        // Assert
        Assert.Equal(UrlLookupStatus.Found, result.Status);
        Assert.NotNull(result.Url);
        Assert.Equal("abc123", result.Url.ShortCode);
        Assert.Equal("https://google.com", result.Url.OriginalUrl);
    }


    [Fact]
    public async Task GetAsync_ShouldReturnNotFound_WhenUrlDoesNotExist()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var dbContext = new AppDbContext(options);

        var generator = new ShortCodeGenerator();

        var service = new UrlShortenerService(
            dbContext,
            generator);

        // Act
        var result = await service.Get("doesnotexist");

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

        var service = new UrlShortenerService(
            dbContext,
            generator);

        // Act
        var result = await service.Get("expired");

        // Assert
        Assert.Equal(UrlLookupStatus.Expired, result.Status);
        Assert.Null( result.Url);
    }
}