using UrlShortener.Api.Jobs;
using UrlShortener.Api.Kafka;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Background
{
    public class AnalyticsBackgroundWorker : BackgroundService
    {
        private readonly IBackgroundTaskQueue _queue;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AnalyticsBackgroundWorker> _logger;



        public AnalyticsBackgroundWorker(IBackgroundTaskQueue queue, IServiceScopeFactory scopeFactory, ILogger<AnalyticsBackgroundWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Analytics background worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var job = await _queue.DequeueAsync(stoppingToken);

                   
                    await ProcessJobAsync(job, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {

                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                    ex,
                    "Error processing analytics background job.");
                }
            }

            _logger.LogInformation("Analytics background worker stopped.");

        }


        private async Task ProcessJobAsync(
            RecordClickJob job,
            CancellationToken cancellationToken)
        {
            const int maxAttempts = 3;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var analyticsService =
                        scope.ServiceProvider
                            .GetRequiredService<IAnalyticsService>();

                    await analyticsService.RecordClickAsync(
                        job.UrlId,
                        job.ShortCode,
                        job.IpAddress,
                        job.UserAgent,
                        job.Referer);

                    return;
                }
                catch (Exception ex) when (attempt < maxAttempts)
                {
                    _logger.LogWarning(
                        ex,
                        "Analytics job failed. Attempt {Attempt}/{MaxAttempts}",
                        attempt,
                        maxAttempts);

                    await Task.Delay(
                        TimeSpan.FromSeconds(attempt),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Analytics job failed after {MaxAttempts} attempts.",
                        maxAttempts);
                }
            }
        }
    }
}
