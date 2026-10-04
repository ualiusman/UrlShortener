using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Events;
using UrlShortener.Api.Jobs;
using UrlShortener.Api.Kafka;
using UrlShortener.Api.Services;

namespace UrlShortener.Controllers
{
    [ApiController]
    public class UrlsController : ControllerBase
    {
        private readonly IUrlShortenerService _urlShortenerService;
        private readonly IAnalyticsService _analyticsService;
        private readonly IAnalyticsEventPublisher _analyticsEventPublisher;
        private readonly KafkaSettings _settings;

        public UrlsController(
            IOptions<KafkaSettings> settings,
            IUrlShortenerService urlShortenerService,
            IAnalyticsService analyticsService,
            IAnalyticsEventPublisher analyticsEventPublisher)
        {
            _settings = settings.Value;
            _urlShortenerService = urlShortenerService;
            _analyticsService = analyticsService;
            _analyticsEventPublisher = analyticsEventPublisher;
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

        [HttpGet("/{shortCode}")]
        [EnableRateLimiting("redirect")]
        public async Task<IActionResult> Get(string shortCode)
        {
            if (string.IsNullOrWhiteSpace(shortCode) || shortCode.Length != 6)
            {
                return BadRequest(new ErrorResponse
                {
                    Error = "InvalidShortCode",
                    Message = "The short code must contain 6 characters."
                });
            }

            var result = await _urlShortenerService.Get(shortCode);

            if (result.Status == UrlLookupStatus.NotFound)
            {
                return NotFound();
            }
            if (result.Status == UrlLookupStatus.Expired)
            {
                return StatusCode(StatusCodes.Status410Gone);
            }

            var url = result.Url!;

            var job = new RecordClickJob(
                Guid.NewGuid(),
                url.Id,
                url.ShortCode,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                Request.Headers.UserAgent.ToString(),
                Request.Headers.Referer.ToString());

            await _analyticsEventPublisher.PublishAsync(
                _settings.ClickEventsTopic,
                job);

            return Redirect(url.OriginalUrl);
        }

        [HttpGet("api/[controller]/{shortCode}/analytics")]
        public async Task<IActionResult> GetAnalytics(string shortCode)
        {
            var analytics = await _analyticsService.GetAnalyticsAsync(shortCode);

            if (analytics == null)
            {
                return NotFound();
            }

            return Ok(analytics);
        }
    }
}
