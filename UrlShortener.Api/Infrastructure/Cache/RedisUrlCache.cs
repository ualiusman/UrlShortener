using StackExchange.Redis;
using System.Text.Json;
using UrlShortener.Api.Core.Services;

namespace UrlShortener.Api.Infrastructure.Cache;

public class RedisUrlCache : IUrlCache
{
    private readonly IDatabase _database;

    public RedisUrlCache(IConnectionMultiplexer redis)
    {
        _database = redis.GetDatabase();
    }

    public async Task<CachedUrl?> GetAsync(string shortCode)
    {
        var key = $"url:{shortCode}";
        var value = await _database.StringGetAsync(key);

        if (value.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<CachedUrl>(value.ToString());
    }

    public async Task SetAsync(string shortCode, CachedUrl cachedUrl, TimeSpan expiration)
    {
        var key = $"url:{shortCode}";
        var value = JsonSerializer.Serialize(cachedUrl);
        await _database.StringSetAsync(key, value, expiration);
    }

    public async Task RemoveAsync(string shortCode)
    {
        var key = $"url:{shortCode}";
        await _database.KeyDeleteAsync(key);
    }
}
