using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using UrlShortener.Api.Events;
using UrlShortener.Api.Jobs;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Kafka
{
    public class AnalyticsKafkaRetryConsumer : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IAnalyticsEventPublisher _publisher;
        private readonly ILogger<AnalyticsKafkaRetryConsumer> _logger;
        private readonly KafkaSettings _settings;

        public AnalyticsKafkaRetryConsumer(
            IServiceScopeFactory scopeFactory,
            IAnalyticsEventPublisher publisher,
            ILogger<AnalyticsKafkaRetryConsumer> logger,
            IOptions<KafkaSettings> settings)
        {
            _scopeFactory = scopeFactory;
            _publisher = publisher;
            _logger = logger;
            _settings = settings.Value;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers =
                    _settings.BootstrapServers,

                GroupId =
                    _settings.RetryConsumerGroup,

                AutoOffsetReset =
                    AutoOffsetReset.Earliest,

                EnableAutoCommit = false
            };

            using var consumer =
                new ConsumerBuilder<Ignore, string>(config)
                    .Build();

            consumer.Subscribe(
                _settings.ClickEventsRetryTopic);

            _logger.LogInformation(
                "Analytics retry Kafka consumer started. " +
                "Topic: {Topic}, Group: {Group}",
                _settings.ClickEventsRetryTopic,
                _settings.RetryConsumerGroup);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    ConsumeResult<Ignore, string> consumeResult;

                    try
                    {
                        consumeResult =
                            consumer.Consume(stoppingToken);
                    }
                    catch (ConsumeException ex)
                    {
                        _logger.LogError(
                            ex,
                            "Kafka retry consume error.");

                        continue;
                    }

                    if (consumeResult?.Message?.Value == null)
                    {
                        continue;
                    }

                    RecordClickJob? job;

                    try
                    {
                        job =
                            JsonSerializer.Deserialize<RecordClickJob>(
                                consumeResult.Message.Value);
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to deserialize retry event.");

                        // Bad message cannot be processed.
                        // Send it to DLQ.
                        //
                        // We cannot deserialize it into RecordClickJob,
                        // so this will be handled separately later.
                        consumer.Commit(consumeResult);

                        continue;
                    }

                    if (job == null)
                    {
                        consumer.Commit(consumeResult);
                        continue;
                    }

                    var processed =
                        await ProcessJobWithRetry(
                            job,
                            stoppingToken);

                    if (processed)
                    {
                        consumer.Commit(consumeResult);

                        _logger.LogInformation(
                            "Retry event {EventId} processed successfully.",
                            job.EventId);

                        continue;
                    }

                    // Retry processing failed.
                    //
                    // Move to DLQ.
                    try
                    {
                        await _publisher.PublishAsync(
                            _settings.ClickEventsDlqTopic,
                            job,
                            stoppingToken);

                        // Only commit retry message after
                        // successfully publishing to DLQ.
                        consumer.Commit(consumeResult);

                        _logger.LogError(
                            "Analytics event {EventId} moved to DLQ.",
                            job.EventId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to publish event {EventId} to DLQ. " +
                            "Retry Kafka message will NOT be committed.",
                            job.EventId);

                        // Do not commit.
                    }
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Analytics retry Kafka consumer is shutting down.");
            }
            finally
            {
                consumer.Close();

                _logger.LogInformation(
                    "Analytics retry Kafka consumer stopped.");
            }
        }

        private async Task<bool> ProcessJobWithRetry(
            RecordClickJob job,
            CancellationToken cancellationToken)
        {
            const int maxAttempts = 3;

            for (var attempt = 1;
                 attempt <= maxAttempts;
                 attempt++)
            {
                try
                {
                    using var scope =
                        _scopeFactory.CreateScope();

                    var analyticsService =
                        scope.ServiceProvider
                            .GetRequiredService<IAnalyticsService>();

                    var idempotencyService =
                        scope.ServiceProvider
                            .GetRequiredService<IEventIdempotencyService>();

                    if (await idempotencyService.IsProcessedAsync(job.EventId, cancellationToken))
                    {
                        _logger.LogInformation(
                            "Retry event {EventId} already processed. Skipping.",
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

                    _logger.LogInformation(
                        "Retry event {EventId} processed successfully " +
                        "on attempt {Attempt}.",
                        job.EventId,
                        attempt);

                    return true;
                }
                catch (Exception ex)
                    when (attempt < maxAttempts)
                {
                    var delay =
                        TimeSpan.FromSeconds(
                            Math.Pow(2, attempt - 1));

                    _logger.LogWarning(
                        ex,
                        "Retry event {EventId} failed. " +
                        "Attempt {Attempt}/{MaxAttempts}. " +
                        "Retrying in {DelaySeconds} seconds.",
                        job.EventId,
                        attempt,
                        maxAttempts,
                        delay.TotalSeconds);

                    await Task.Delay(
                        delay,
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Retry event {EventId} failed after " +
                        "{MaxAttempts} attempts.",
                        job.EventId,
                        maxAttempts);

                    return false;
                }
            }

            return false;
        }
    }
}
