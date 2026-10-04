using Confluent.Kafka;
using Microsoft.Extensions.Options;
using System.Text.Json;
using UrlShortener.Api.Jobs;
using UrlShortener.Api.Kafka;

namespace UrlShortener.Api.Events
{
    public class KafkaAnalyticsEventPublisher : IAnalyticsEventPublisher, IDisposable
    {
        private readonly IProducer<string, string> _producer;
        private readonly KafkaSettings _settings;
        private readonly ILogger<KafkaAnalyticsEventPublisher> _logger;

        public KafkaAnalyticsEventPublisher(
            IOptions<KafkaSettings> settings,
            ILogger<KafkaAnalyticsEventPublisher> logger)
        {
            _settings = settings.Value;
            _logger = logger;

            var config = new ProducerConfig
            {
                BootstrapServers = _settings.BootstrapServers,
                Acks = Acks.Leader,
                MessageTimeoutMs = 5000
            };

            _producer = new ProducerBuilder<string, string>(config).Build();
        }

        public async Task PublishAsync(RecordClickJob job, CancellationToken cancellationToken = default)
        {
            var payload = JsonSerializer.Serialize(job);

            var message = new Message<string, string>
            {
                Key = job.ShortCode,
                Value = payload
            };

            try
            {
                var result = await _producer.ProduceAsync(
                    _settings.ClickEventsTopic,
                    message,
                    cancellationToken);

                _logger.LogDebug(
                    "Published click event for {ShortCode} to partition {Partition} offset {Offset}",
                    job.ShortCode,
                    result.Partition.Value,
                    result.Offset.Value);
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to publish click event for {ShortCode}: {Reason}",
                    job.ShortCode,
                    ex.Error.Reason);

                throw;
            }
        }

        public void Dispose()
        {
            // Flush any pending messages before disposing
            _producer.Flush(TimeSpan.FromSeconds(5));
            _producer.Dispose();
        }
    }
}
