namespace UrlShortener.Api.Kafka
{
    public class KafkaSettings
    {
        public string BootstrapServers { get; set; } = string.Empty;
        public string ClickEventsTopic { get; set; } = string.Empty;
        public string ConsumerGroup { get; set; } = string.Empty;
        public string ClickEventsRetryTopic { get; set; } = string.Empty;
        public string ClickEventsDlqTopic { get; set; } = string.Empty;
        public string RetryConsumerGroup { get; set; } = string.Empty;


    }
}
