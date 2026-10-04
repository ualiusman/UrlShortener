namespace UrlShortener.Api.Kafka
{
    public class KafkaSettings
    {
        public string BootstrapServers { get; set; } = "localhost:9092";
        public string ClickEventsTopic { get; set; } = "url-click-events";
        public string ConsumerGroup { get; set; } = "analytics-service";
    }
}
