using System.Threading.Channels;
using UrlShortener.Api.Jobs;

namespace UrlShortener.Api.Background
{
    public class BackgroundTaskQueue : IBackgroundTaskQueue
    {
        private readonly Channel<RecordClickJob> _queue;


        public BackgroundTaskQueue()
        {
            var options = new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            };

            _queue = Channel.CreateBounded<RecordClickJob>(options);
        }

        public async ValueTask QueueAsync(RecordClickJob job, CancellationToken cancellationToken = default)
        {
            await _queue.Writer.WriteAsync(job, cancellationToken);
        }

        public async ValueTask<RecordClickJob> DequeueAsync(CancellationToken cancellationToken)
        {
            return await _queue.Reader.ReadAsync(cancellationToken);
        }
    }
}
