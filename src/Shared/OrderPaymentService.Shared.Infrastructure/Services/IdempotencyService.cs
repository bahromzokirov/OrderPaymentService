using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using OrderPaymentService.Shared.Abstractions;

namespace OrderPaymentService.Shared.Infrastructure.Services;

public class IdempotencyService(IDistributedCache cache) : IIdempotencyService
{
    private static readonly TimeSpan DefaultExpiry = TimeSpan.FromHours(24);
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        var value = await cache.GetAsync(FormatKey(key), cancellationToken);
        return value != null;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        var value = await cache.GetStringAsync(FormatKey(key), cancellationToken);
        return value == null ? null : JsonSerializer.Deserialize<T>(value, JsonOptions);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default) where T : class
    {
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiry ?? DefaultExpiry
        };

        var json = JsonSerializer.Serialize(value, JsonOptions);
        await cache.SetStringAsync(FormatKey(key), json, options, cancellationToken);
    }

    private static string FormatKey(string key) => $"idempotency:{key}";
}
