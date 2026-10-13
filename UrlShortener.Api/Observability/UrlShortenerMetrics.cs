using System.Diagnostics.Metrics;

namespace UrlShortener.Api.Observability
{
    public sealed class UrlShortenerMetrics
    {
        public const string MeterName = "UrlShortener.Api";

        private readonly Counter<long> _created;
        private readonly Counter<long> _redirects;

        public UrlShortenerMetrics(IMeterFactory meterFactory)
        {
            var meter = meterFactory.Create(MeterName);

            _created = meter.CreateCounter<long>(
                "url_shortener_created_total");

            _redirects = meter.CreateCounter<long>(
                "url_shortener_redirects_total");
        }

        public void UrlCreated() => _created.Add(1);

        public void Redirect(string outcome) =>
            _redirects.Add(1,
                new KeyValuePair<string, object?>("outcome", outcome));
    }
}
