using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
        [EnableRateLimiting("url-create")]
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
        [EnableRateLimiting("redirect")]
        [HttpGet("{shortCode}")]
        public async  Task<IActionResult> Get(string shortCode)
        {

            if (string.IsNullOrWhiteSpace(shortCode) ||
    shortCode.Length != 6)
            {
                return BadRequest(new ErrorResponse
                {
                    Error = "InvalidShortCode",
                    Message = "The short code must contain 6 characters."
                });
            }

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