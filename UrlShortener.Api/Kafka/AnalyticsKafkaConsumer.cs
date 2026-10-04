using Confluent.Kafka;
using Microsoft.Extensions.Options;
using System.Text.Json;
using UrlShortener.Api.Events;
using UrlShortener.Api.Jobs;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Kafka
{
    public class AnalyticsKafkaConsumer : BackgroundService
    {
        private readonly KafkaSettings _settings;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IAnalyticsEventPublisher _publisher;
        private readonly ILogger<AnalyticsKafkaConsumer> _logger;

        public AnalyticsKafkaConsumer(
            IOptions<KafkaSettings> settings,
            IServiceScopeFactory scopeFactory,
            IAnalyticsEventPublisher publisher,
            ILogger<AnalyticsKafkaConsumer> logger)
        {
            _settings = settings.Value;
            _scopeFactory = scopeFactory;
            _publisher = publisher;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Analytics Kafka consumer starting.");

            // Run the blocking Kafka poll loop on a background thread
            // so it doesn't block the ASP.NET startup pipeline.
            await Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);

            _logger.LogInformation("Analytics Kafka consumer stopped.");
        }

        private void ConsumeLoop(CancellationToken stoppingToken)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = _settings.BootstrapServers,
                GroupId = _settings.ConsumerGroup,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                // Disable auto-commit so we commit only after successful processing
                EnableAutoCommit = false
            };

            using var consumer = new ConsumerBuilder<string, string>(config)
                .SetErrorHandler((_, e) =>
                    _logger.LogError("Kafka consumer error: {Reason}", e.Reason))
                .Build();

            consumer.Subscribe(_settings.ClickEventsTopic);

            _logger.LogInformation(
                "Subscribed to topic {Topic} with group {Group}",
                _settings.ClickEventsTopic,
                _settings.ConsumerGroup);

            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result = null;

                try
                {
                    result = consumer.Consume(stoppingToken);

                    if (result?.Message?.Value == null)
                        continue;

                    var job = JsonSerializer.Deserialize<RecordClickJob>(result.Message.Value);

                    if (job == null)
                    {
                        _logger.LogWarning(
                            "Received null job after deserialization. Raw: {Raw}",
                            result.Message.Value);
                        consumer.Commit(result);
                        continue;
                    }

                    var processed = ProcessJobWithRetry(job, stoppingToken).GetAwaiter().GetResult();
                    if (processed)
                    {
                        // Commit offset only after successful processing
                        consumer.Commit(result);
                        _logger.LogInformation("Kafka message committed. EventId: {EventId}", job.EventId);
                    }
                    else
                    {
                        // All local retries exhausted — forward to retry topic.
                        // Do NOT commit yet; publish first so we never lose the event.
                        try
                        {
                            _publisher.PublishAsync(
                                _settings.ClickEventsRetryTopic,
                                job,
                                stoppingToken).GetAwaiter().GetResult();

                            consumer.Commit(result);

                            _logger.LogWarning(
                                "Analytics event {EventId} forwarded to retry topic.",
                                job.EventId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(
                                ex,
                                "Failed to forward event {EventId} to retry topic. " +
                                "Message will NOT be committed and will be reprocessed.",
                                job.EventId);

                            // Do not commit — Kafka will redeliver the message.
                        }
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Kafka consume error: {Reason}", ex.Error.Reason);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled error processing Kafka message.");
                }
            }

            consumer.Close();
        }

        private async Task<bool> ProcessJobWithRetry(RecordClickJob job, CancellationToken cancellationToken)
        {
            const int maxAttempts = 3;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var analyticsService = scope.ServiceProvider.GetRequiredService<IAnalyticsService>();
                    var idempotencyService = scope.ServiceProvider.GetRequiredService<IEventIdempotencyService>();

                    if (await idempotencyService.IsProcessedAsync(job.EventId, cancellationToken))
                    {
                        _logger.LogInformation(
                            "Event {EventId} already processed. Skipping.",
                            job.EventId);
                        return true;
                    }

                    await analyticsService.RecordClickAsync(
                        job.UrlId,
                        job.ShortCode,
                        job.IpAddress,
                        job.UserAgent,
                        job.Referer);

                    await idempotencyService.MarkProcessedAsync(job.EventId, cancellationToken);

                    return true;
                }
                catch (Exception ex) when (attempt < maxAttempts)
                {
                    _logger.LogWarning(
                        ex,
                        "Analytics job failed. Attempt {Attempt}/{MaxAttempts} for {ShortCode}",
                        attempt,
                        maxAttempts,
                        job.ShortCode);

                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Analytics job for {ShortCode} failed after {MaxAttempts} attempts. Skipping.",
                        job.ShortCode,
                        maxAttempts);

                    return false;
                }
            }

            return false;
        }
    }
}
