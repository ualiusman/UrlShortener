using StackExchange.Redis;
using UrlShortener.Api.Common;
using UrlShortener.Api.Core.Services;

namespace UrlShortener.Api.Infrastructure.RateLimiting
{
    public class RedisRateLimiter : IDistributedRateLimiter
    {
        private readonly IConnectionMultiplexer _redis;

        private const string LuaScript = """
        local current = redis.call('INCR', KEYS[1])

        if current == 1 then
            redis.call('EXPIRE', KEYS[1], ARGV[1])
        end

        local ttl = redis.call('TTL', KEYS[1])

        return { current, ttl }
        """;

        public RedisRateLimiter(
            IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task<RateLimitResult> CheckAsync(
            string key,
            RateLimitOptions options)
        {
            var database = _redis.GetDatabase();

            var now = DateTimeOffset.UtcNow;

            var windowSeconds =
                (long)options.Window.TotalSeconds;

            // Fixed window number.
            //
            // Example for 60-second window:
            //
            // 12:00:00 - 12:00:59 => window X
            // 12:01:00 - 12:01:59 => window X + 1
            //
            var windowNumber =
                now.ToUnixTimeSeconds() / windowSeconds;

            var redisKey =
                $"rate-limit:{key}:{windowNumber}";

            var result = (RedisResult[])await database
                .ScriptEvaluateAsync(
                    LuaScript,
                    new RedisKey[]
                    {
                    redisKey
                    },
                    new RedisValue[]
                    {
                    windowSeconds
                    });

            var currentCount =
                (long)result[0];

            var ttlSeconds =
                (long)result[1];

            var retryAfter =
                TimeSpan.FromSeconds(
                    Math.Max(1, ttlSeconds));

            var allowed =
                currentCount <= options.PermitLimit;

            return new RateLimitResult(
                Allowed: allowed,
                CurrentCount: currentCount,
                RetryAfter: retryAfter);
        }
    }
}
