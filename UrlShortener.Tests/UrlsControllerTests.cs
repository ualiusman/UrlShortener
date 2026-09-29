using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Services;
using UrlShortener.Controllers;

namespace UrlShortener.Tests
{
    public class UrlsControllerTests
    {
        [Fact]
        public void Create_ShouldReturnBadRequest_WhenRequestIsNull()
        {
            var service = new UrlShortenerService();
            var controller = new UrlsController(service);

            var result =  controller.Create(null);

            Assert.IsType<BadRequestResult>(result);
        }

        [Fact]
        public void Create_ShouldReturnOk_WhenRequestIsValid()
        {
            var service = new UrlShortenerService();
            var controller = new UrlsController(service);

            var request = new CreateShortUrlRequest
            {
                Url = "https://www.google.com"
            };

            var result = controller.Create(request);
            var okResult = Assert.IsType<OkObjectResult>(result);

            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task Get_ShouldReturnNotFound_WhenShortCodeDoesNotExist()
        {
            var service = new UrlShortenerService();
            var controller = new UrlsController(service);

            var result = await controller.Get("doesnotexist");

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Get_ShouldReturnRedirect_WhenShortCodeExists()
        {
            var service = new UrlShortenerService();

            var created = await service.Create("https://www.google.com");

            var controller = new UrlsController(service);

            var result = await controller.Get(created.ShortCode);

            var redirectResult = Assert.IsType<RedirectResult>(result);

            Assert.Equal(
                "https://www.google.com",
                redirectResult.Url);
        }
    }
}
