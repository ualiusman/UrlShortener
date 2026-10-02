using StackExchange.Redis;

namespace UrlShortener.Api.Services
{
    public class RedisUrlCache : IUrlCache
    {

        private readonly IDatabase _database;

        public RedisUrlCache(IConnectionMultiplexer redis)
        {
            _database = redis.GetDatabase();
        }

        public async Task<string?> GetAsync(string shortCode)
        {
            var key = $"url:{shortCode}";

            return await _database.StringGetAsync(key);
        }

        public async Task RemoveAsync(string shortCode)
        {
            var key = $"url:{shortCode}";
           await _database.KeyDeleteAsync(key);
        }

        public async Task SetAsync(string shortCode, string originalUrl, TimeSpan expiration)
        {
            var key = $"url:{shortCode}";
            await _database.StringSetAsync(key, originalUrl, expiration);
        }
    }
}
