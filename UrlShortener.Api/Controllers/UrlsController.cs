using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

namespace UrlShortener.Controllers
{
    [ApiController]
    public class UrlsController: ControllerBase
    {
        private readonly IUrlShortenerService _urlShortenerService;

        public UrlsController(IUrlShortenerService urlShortenerService)
        {
            _urlShortenerService = urlShortenerService;
        }

        [Route("api/[controller]")]
        [HttpPost]
        public async Task<IActionResult> Create(CreateShortUrlRequest urlRequest)
        {
            if (urlRequest == null)
            {
                return BadRequest();
            }

            var result = await _urlShortenerService.Create(urlRequest.Url);

            return Ok(result);
        }

        [Route("/")]
        [HttpGet("{shortCode}")]
        public async  Task<IActionResult> Get(string shortCode)
        {
            var result = await _urlShortenerService.Get(shortCode);

            if(result == null)
            {
                return NotFound();
            }

            return Redirect(result.OriginalUrl);
        }
    }
}