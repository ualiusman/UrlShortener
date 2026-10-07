using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Text.Json;
using UrlShortener.Api.Application.Helpers;
using UrlShortener.Api.Application.Services;
using UrlShortener.Api.Core.Services;
using UrlShortener.Api.Infrastructure.Cache;
using UrlShortener.Api.Infrastructure.Data;
using UrlShortener.Api.Infrastructure.Instance;
using UrlShortener.Api.Infrastructure.Messaging.Consumers;
using UrlShortener.Api.Infrastructure.Messaging.Publisher;
using UrlShortener.Api.Infrastructure.Messaging.Settings;
using UrlShortener.Api.Infrastructure.RateLimiting;
using UrlShortener.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ── MVC & OpenAPI ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ── Database ──────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Redis ─────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(
        builder.Configuration.GetConnectionString("Redis")!));

// ── Exception Handling ────────────────────────────────────────────────────────
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

// ── Application Services ──────────────────────────────────────────────────────
builder.Services.AddScoped<IUrlShortenerService, UrlShortenerService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<ShortCodeGenerator>();
builder.Services.AddScoped<UrlValidator>();

// ── Cache ─────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IUrlCache, RedisUrlCache>();
builder.Services.AddSingleton<IDistributedRateLimiter, RedisRateLimiter>();
builder.Services.AddSingleton<InstanceInfo>();

// ── Kafka ─────────────────────────────────────────────────────────────────────
builder.Services.Configure<KafkaSettings>(
    builder.Configuration.GetSection("Kafka"));

builder.Services.AddSingleton<IAnalyticsEventPublisher, KafkaAnalyticsEventPublisher>();
builder.Services.AddHostedService<AnalyticsKafkaConsumer>();
builder.Services.AddHostedService<AnalyticsKafkaRetryConsumer>();

// ── Pipeline ──────────────────────────────────────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseHttpsRedirection();
app.UseRouting();
app.UseExceptionHandler();
app.UseMiddleware<RedisRateLimitMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = report.Status.ToString()
        };

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(response));
    }
});

app.Run();

public partial class Program { }
