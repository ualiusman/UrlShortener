using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace UrlShortener.Tests;

public class RateLimitTests :
    IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RateLimitTests(
        WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_ShouldAllowFirst10Requests()
    {
        for (int i = 0; i < 10; i++)
        {
            var response = await _client.PostAsJsonAsync(
                "/api/urls",
                new
                {
                    url = "https://google.com"
                });

            Assert.NotEqual(
                HttpStatusCode.TooManyRequests,
                response.StatusCode);
        }
    }

    [Fact]
    public async Task Create_ShouldReturn429_WhenLimitExceeded()
    {
        for (int i = 0; i < 10; i++)
        {
            await _client.PostAsJsonAsync(
                "/api/urls",
                new
                {
                    url = "https://google.com"
                });
        }

        var response = await _client.PostAsJsonAsync(
            "/api/urls",
            new
            {
                url = "https://google.com"
            });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_ShouldReturnRetryAfter_WhenLimitExceeded()
    {
        for (int i = 0; i < 10; i++)
        {
            await _client.PostAsJsonAsync(
                "/api/urls",
                new
                {
                    url = "https://google.com"
                });
        }

        var response = await _client.PostAsJsonAsync(
            "/api/urls",
            new
            {
                url = "https://google.com"
            });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            response.StatusCode);

        Assert.True(
            response.Headers.TryGetValues(
                "Retry-After",
                out var values));

        Assert.Contains("60", values);
    }
}