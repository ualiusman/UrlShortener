using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UrlShortener.Api.Application.Commands.CreateUrl;
using UrlShortener.Api.Application.Helpers;
using UrlShortener.Api.Application.Queries.GetAnalytics;
using UrlShortener.Api.Application.Queries.GetUrlByShortCode;
using UrlShortener.Api.Common;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Infrastructure.Messaging.Publisher;
using UrlShortener.Api.Infrastructure.Messaging.Settings;
using UrlShortener.Api.Infrastructure.RateLimiting;
using UrlShortener.Api.Observability;

namespace UrlShortener.Api.Controllers;

[ApiController]
public class UrlsController : ControllerBase
{
    private readonly CreateUrlCommandHandler _createHandler;
    private readonly GetUrlByShortCodeQueryHandler _getUrlHandler;
    private readonly GetAnalyticsQueryHandler _getAnalyticsHandler;
    private readonly UrlValidator _urlValidator;
    private readonly IAnalyticsEventPublisher _analyticsEventPublisher;
    private readonly KafkaSettings _settings;

    private readonly UrlShortenerMetrics _metrics;

    public UrlsController(
        IOptions<KafkaSettings> settings,
        CreateUrlCommandHandler createHandler,
        GetUrlByShortCodeQueryHandler getUrlHandler,
        GetAnalyticsQueryHandler getAnalyticsHandler,
        UrlValidator urlValidator,
        IAnalyticsEventPublisher analyticsEventPublisher, UrlShortenerMetrics metrics)
    {
        _settings = settings.Value;
        _createHandler = createHandler;
        _getUrlHandler = getUrlHandler;
        _getAnalyticsHandler = getAnalyticsHandler;
        _urlValidator = urlValidator;
        _analyticsEventPublisher = analyticsEventPublisher;
        _metrics = metrics;
    }

    [HttpPost("api/[controller]")]
    [RedisRateLimit("url-create")]
    public async Task<IActionResult> Create(CreateShortUrlRequest urlRequest)
    {
        if (urlRequest == null)
            return BadRequest();

        if (!_urlValidator.IsValid(urlRequest.Url))
            return BadRequest(new ErrorResponse
            {
                Error = "InvalidUrl",
                Message = "The provided URL is not valid."
            });

        var result = await _createHandler.HandleAsync(new CreateUrlCommand(urlRequest.Url));
        _metrics.UrlCreated();
        return Ok(result);
    }

    [HttpGet("/{shortCode}")]
    [RedisRateLimit("redirect")]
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

        var result = await _getUrlHandler.HandleAsync(new GetUrlByShortCodeQuery(shortCode));

        if (result.Status == UrlLookupStatus.NotFound)
            return NotFound();

        if (result.Status == UrlLookupStatus.Expired)
            return StatusCode(StatusCodes.Status410Gone);

        var url = result.Url!;

        var job = new RecordClickJob(
            Guid.NewGuid(),
            url.Id,
            url.ShortCode,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            Request.Headers.Referer.ToString());

        await _analyticsEventPublisher.PublishAsync(_settings.ClickEventsTopic, job);
        _metrics.Redirect("success");
        return Redirect(url.OriginalUrl);
    }

    [HttpGet("api/[controller]/{shortCode}/analytics")]
    public async Task<IActionResult> GetAnalytics(string shortCode)
    {
        var analytics = await _getAnalyticsHandler.HandleAsync(new GetAnalyticsQuery(shortCode));

        if (analytics == null)
            return NotFound();

        return Ok(analytics);
    }
}
