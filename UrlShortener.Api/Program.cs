using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using StackExchange.Redis;
using System.Text.Json;
using UrlShortener.Api.Application.Commands.CreateUrl;
using UrlShortener.Api.Application.Commands.ProcessClickEvent;
using UrlShortener.Api.Application.Helpers;
using UrlShortener.Api.Application.Queries.GetAnalytics;
using UrlShortener.Api.Application.Queries.GetUrlByShortCode;
using UrlShortener.Api.Core.Services;
using UrlShortener.Api.Infrastructure.Cache;
using UrlShortener.Api.Infrastructure.Data;
using UrlShortener.Api.Infrastructure.Instance;
using UrlShortener.Api.Infrastructure.Messaging.Consumers;
using UrlShortener.Api.Infrastructure.Messaging.Publisher;
using UrlShortener.Api.Infrastructure.Messaging.Settings;
using UrlShortener.Api.Infrastructure.RateLimiting;
using UrlShortener.Api.Middleware;
using UrlShortener.Api.Observability;


var builder = WebApplication.CreateBuilder(args);

// ── MVC & OpenAPI ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ── Database ──────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<ReadAppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ReadConnection")));

// ── Redis ─────────────────────────────────────────────────────────────────────
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(
        builder.Configuration.GetConnectionString("Redis")!));

// ── Exception Handling ────────────────────────────────────────────────────────
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

// ── Helpers ───────────────────────────────────────────────────────────────────
builder.Services.AddScoped<ShortCodeGenerator>();
builder.Services.AddScoped<UrlValidator>();

// ── CQRS Handlers ─────────────────────────────────────────────────────────────
// Commands — write through primary AppDbContext
builder.Services.AddScoped<CreateUrlCommandHandler>();
builder.Services.AddScoped<ProcessClickEventCommandHandler>();

// Queries — read through ReadAppDbContext
builder.Services.AddScoped<GetUrlByShortCodeQueryHandler>();
builder.Services.AddScoped<GetAnalyticsQueryHandler>();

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

// open telemery for observabilty  ---------------------

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(
            serviceName: "url-shortener-api",
            serviceVersion: "1.0.0"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddMeter(UrlShortenerMetrics.MeterName)
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation()
        .AddOtlpExporter());

builder.Services.AddSingleton<UrlShortenerMetrics>();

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
