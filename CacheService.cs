using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;

namespace DataServiceApp.Services;

public class CacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<CacheService> _logger;
    private readonly TimeSpan _expiration;
    private readonly object _lock = new();
    private CancellationTokenSource _cts = new();

    public CacheService(IMemoryCache cache, IConfiguration config, ILogger<CacheService> logger)
    {
        _cache = cache;
        _logger = logger;

        // Configurable expiration from appsettings.json (default 5 minutes)
        int minutes = config.GetValue<int?>("Cache:Minutes") ?? 5;
        _expiration = TimeSpan.FromMinutes(minutes);
    }

    public T? GetOrAdd<T>(string key, Func<T?> loader) where T : class
    {
        if (_cache.TryGetValue(key, out T? cached))
        {
            _logger.LogInformation("CACHE HIT: {Key}", key);
            return cached;
        }

        _logger.LogInformation("CACHE MISS: {Key}", key);
        var value = loader();

        if (value != null)
        {
            CancellationTokenSource cts;
            lock (_lock) { cts = _cts; }

            var options = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(_expiration)
                .AddExpirationToken(new CancellationChangeToken(cts.Token));

            _cache.Set(key, value, options);
        }

        return value;
    }

    // Called after any write (insert/update/delete/order) so clients never see stale data
    public void InvalidateAll()
    {
        lock (_lock)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = new CancellationTokenSource();
        }
        _logger.LogInformation("CACHE INVALIDATED");
    }
}