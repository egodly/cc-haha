using System.Text.Json;
using StackExchange.Redis;

namespace Intranet.Portal.Api.Infrastructure.Sessions;

/// <summary>基于 Redis 的实现，用于多实例部署下共享二维码/会话状态。</summary>
public class RedisTempStore : ITempStore
{
    private readonly IDatabase _db;

    public RedisTempStore(IConnectionMultiplexer redis) => _db = redis.GetDatabase();

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
        => await _db.StringSetAsync(key, JsonSerializer.Serialize(value), ttl);

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var val = await _db.StringGetAsync(key);
        return val.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>((string)val!);
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
        => await _db.KeyDeleteAsync(key);

    public async Task<bool> RefreshAsync(string key, TimeSpan ttl, CancellationToken ct = default)
        => await _db.KeyExpireAsync(key, ttl);
}
