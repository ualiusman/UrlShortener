
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;
using UrlShortener.Controllers;

namespace UrlShortener.Tests;

public class UrlsControllerTests
{
    private readonly Mock<IUrlShortenerService> _serviceMock;
    private readonly UrlsController _controller;

    public UrlsControllerTests()
    {
        _serviceMock = new Mock<IUrlShortenerService>();

        _controller = new UrlsController(
            _serviceMock.Object);
    }


[Fact]
public async Task Create_ShouldReturnBadRequest_WhenRequestIsNull()
    {
        // Act
        var result = await _controller.Create(null!);

        // Assert
        Assert.IsType<BadRequestResult>(result);
    }


    [Fact]
    public async Task Create_ShouldReturnOk_WhenRequestIsValid()
    {
        // Arrange
        var request = new CreateShortUrlRequest
        {
            Url = "https://google.com"
        };

        var expectedUrl = new Url
        {
            ShortCode = "abc123",
            OriginalUrl = "https://google.com",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        _serviceMock
            .Setup(x => x.Create(request.Url))
            .ReturnsAsync(expectedUrl);

        // Act
        var result = await _controller.Create(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        var returnedUrl = Assert.IsType<Url>(okResult.Value);

        Assert.Equal("abc123", returnedUrl.ShortCode);
        Assert.Equal("https://google.com", returnedUrl.OriginalUrl);
    }


    [Fact]
    public async Task Get_ShouldReturnBadRequest_WhenShortCodeIsEmpty()
    {
        // Act
        var result = await _controller.Get("");

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);

        var error = Assert.IsType<ErrorResponse>(badRequest.Value);

        Assert.Equal("InvalidShortCode", error.Error);
        Assert.Equal(
            "The short code must contain 6 characters.",
            error.Message);
    }

    [Fact]
    public async Task Get_ShouldReturnBadRequest_WhenShortCodeIsNot6Characters()
    {
        // Act
        var result = await _controller.Get("abc");

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);

        var error = Assert.IsType<ErrorResponse>(badRequest.Value);

        Assert.Equal("InvalidShortCode", error.Error);
        Assert.Equal(
            "The short code must contain 6 characters.",
            error.Message);
    }

    [Fact]
    public async Task Get_ShouldReturnNotFound_WhenShortCodeDoesNotExist()
    {
        // Arrange
        _serviceMock
            .Setup(x => x.Get("abc123"))
            .ReturnsAsync(new UrlLookupResult
            {
                Status = UrlLookupStatus.NotFound
            });

        // Act
        var result = await _controller.Get("abc123");

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Get_ShouldReturnGone_WhenUrlHasExpired()
    {
        // Arrange
        _serviceMock
            .Setup(x => x.Get("abc123"))
            .ReturnsAsync(new UrlLookupResult
            {
                Status = UrlLookupStatus.Expired
            });

        // Act
        var result = await _controller.Get("abc123");

        // Assert
        var statusCode = Assert.IsType<StatusCodeResult>(result);

        Assert.Equal(
            StatusCodes.Status410Gone,
            statusCode.StatusCode);
    }

    [Fact]
    public async Task Get_ShouldRedirect_WhenUrlIsFound()
    {
        // Arrange
        var url = new Url
        {
            ShortCode = "abc123",
            OriginalUrl = "https://google.com",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = null
        };

        _serviceMock
            .Setup(x => x.Get("abc123"))
            .ReturnsAsync(new UrlLookupResult
            {
                Status = UrlLookupStatus.Found,
                Url = url
            });

        // Act
        var result = await _controller.Get("abc123");

        // Assert
        var redirect = Assert.IsType<RedirectResult>(result);

        Assert.Equal(
            "https://google.com",
            redirect.Url);
    }
}
