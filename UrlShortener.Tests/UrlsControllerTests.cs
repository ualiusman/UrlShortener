using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;
using UrlShortener.Controllers;

namespace UrlShortener.Tests
{
    public class UrlsControllerTests
    {
        [Fact]
        public async Task Create_ShouldReturnBadRequest_WhenRequestIsNull()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

            using var dbContext = new AppDbContext(options);

            var generator = new ShortCodeGenerator();

            var service = new UrlShortenerService(
                dbContext,
                generator);
            var controller = new UrlsController(service);

            var result = await  controller.Create(null);

            Assert.IsType<BadRequestResult>(result);
        }

        [Fact]
        public async Task Create_ShouldReturnOk_WhenRequestIsValid()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

            using var dbContext = new AppDbContext(options);

            var generator = new ShortCodeGenerator();

            var service = new UrlShortenerService(
                dbContext,
                generator);
            var controller = new UrlsController(service);

            var request = new CreateShortUrlRequest
            {
                Url = "https://www.google.com"
            };

            var result = await controller.Create(request);
            var okResult = Assert.IsType<OkObjectResult>(result);

            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task Get_ShouldReturnNotFound_WhenShortCodeDoesNotExist()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

            using var dbContext = new AppDbContext(options);

            var generator = new ShortCodeGenerator();

            var service = new UrlShortenerService(
                dbContext,
                generator);
            var controller = new UrlsController(service);

            var result = await controller.Get("doesnotexist");

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Get_ShouldReturnRedirect_WhenShortCodeExists()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;

            using var dbContext = new AppDbContext(options);

            var generator = new ShortCodeGenerator();

            var service = new UrlShortenerService(
                dbContext,
                generator);

            var created = await service.Create("https://www.google.com");

            var controller = new UrlsController(service);

            var result = await controller.Get(created.ShortCode);

            var redirectResult = Assert.IsType<RedirectResult>(result);

            Assert.Equal(
                "https://www.google.com",
                redirectResult.Url);
        }
        [Fact]
        public async Task Get_ShouldReturnGone_WhenUrlIsExpired()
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

            var controller = new UrlsController(service);

            // Act
            var result = await controller.Get("expired");

            // Assert
            var statusResult = Assert.IsType<StatusCodeResult>(result);

            Assert.Equal(410, statusResult.StatusCode);
        }
    }
}
