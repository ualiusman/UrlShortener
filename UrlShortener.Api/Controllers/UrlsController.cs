using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.DTOs;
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

            if(result!.Status == UrlLookupStatus.NotFound)
            {
                return NotFound();
            }
            if(result.Status == UrlLookupStatus.Expired)
            {
                return StatusCode(StatusCodes.Status410Gone);
            }

            return Redirect(result.Url!.OriginalUrl);
        }
    }
}