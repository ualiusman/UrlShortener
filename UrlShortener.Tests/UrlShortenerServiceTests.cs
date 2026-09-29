using Microsoft.VisualBasic;
using UrlShortener.Api.Services;

namespace UrlShortener.Tests;

public class UrlShortenerServiceTests
{
    [Fact]
    public async Task Create_ShouldCreateShortUrl()
    {
        var service = new UrlShortenerService();

        var result = await service.Create("https://google.com");

        Assert.NotNull(result);
        Assert.NotEmpty(result.ShortCode);
        Assert.Equal("https://google.com", result.OriginalUrl);
    }

    [Fact]
    public async Task Get_ShouldReturnUrl_WhenShortCodeExists()
    {
        var service = new UrlShortenerService();

        var created = await service.Create("https://google.com");

        var result = await service.Get(created.ShortCode);

        Assert.NotNull(result);
        Assert.Equal("https://google.com", result.OriginalUrl);
        Assert.Equal(created.ShortCode, result.ShortCode);
    }

    [Fact]
    public async Task Get_ShouldReturnNull_WhenShortCodeDoesNotExist()
    {
        var service = new UrlShortenerService();

        var result = await service.Get("doesnotexist");

        Assert.Null(result);
    }
    [Fact]
    public async Task Create_ShouldGenerateDifferentShortCodes()
    {
        var service = new UrlShortenerService();

        var first = await service.Create("https://google.com");
        var second = await service.Create("https://microsoft.com");

        Assert.NotEqual(first.ShortCode, second.ShortCode);
    }
}