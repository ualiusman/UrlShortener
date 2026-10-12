using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Application.Helpers;
using UrlShortener.Api.Core.Models;
using UrlShortener.Api.Infrastructure.Data;

namespace UrlShortener.Api.Application.Commands.CreateUrl;

/// <summary>
/// Handles URL creation. Always writes to the primary DbContext.
/// </summary>
public sealed class CreateUrlCommandHandler
{
    private readonly AppDbContext _writeContext;
    private readonly ShortCodeGenerator _shortCodeGenerator;
    private readonly ILogger<CreateUrlCommandHandler> _logger;

    public CreateUrlCommandHandler(
        AppDbContext writeContext,
        ShortCodeGenerator shortCodeGenerator,
        ILogger<CreateUrlCommandHandler> logger)
    {
        _writeContext = writeContext;
        _shortCodeGenerator = shortCodeGenerator;
        _logger = logger;
    }

    public async Task<Url> HandleAsync(CreateUrlCommand command)
    {
        // Generate a unique short code, retrying on collision
        string shortCode;
        do
        {
            shortCode = _shortCodeGenerator.Generate();
        }
        while (await _writeContext.Urls.AnyAsync(x => x.ShortCode == shortCode));

        var url = new Url
        {
            CreatedAt = DateTime.UtcNow,
            OriginalUrl = command.OriginalUrl,
            ShortCode = shortCode,
            ExpiresAt = null
        };

        _writeContext.Urls.Add(url);
        await _writeContext.SaveChangesAsync();

        _logger.LogInformation(
            "Created short URL {ShortCode} -> {OriginalUrl}",
            shortCode,
            command.OriginalUrl);

        return url;
    }
}
