using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ShifaBook.Application.Interfaces;

namespace ShifaBook.Infrastructure.Caching;

public class CacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<CacheService> _logger;

    public CacheService(IMemoryCache cache, ILogger<CacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? absoluteExpiration = null)
    {
        if (_cache.TryGetValue(key, out T? cached) && cached is not null)
        {
            _logger.LogInformation("Cache HIT for key {CacheKey}", key);
            return cached;
        }

        _logger.LogInformation("Cache MISS for key {CacheKey}", key);
        var value = await factory();

        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = absoluteExpiration ?? TimeSpan.FromSeconds(60)
        };
        _cache.Set(key, value, options);
        return value;
    }

    public void Remove(string key)
    {
        _cache.Remove(key);
        _logger.LogInformation("Cache INVALIDATED for key {CacheKey}", key);
    }
}
