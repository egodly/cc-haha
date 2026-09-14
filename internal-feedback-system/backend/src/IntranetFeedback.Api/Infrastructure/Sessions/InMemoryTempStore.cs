using System.Collections.Concurrent;
using System.Text.Json;

namespace IntranetFeedback.Api.Infrastructure.Sessions;

/// <summary>进程内实现，仅供未配置 Redis 的单实例开发环境使用。</summary>
public class InMemoryTempStore : ITempStore
{
    private sealed record Entry(string Json, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<string, Entry> _map = new();

    private void Sweep()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var kv in _map)
            if (kv.Value.ExpiresAt <= now)
                _map.TryRemove(kv.Key, out _);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
    {
        Sweep();
        _map[key] = new Entry(JsonSerializer.Serialize(value), DateTimeOffset.UtcNow.Add(ttl));
        return Task.CompletedTask;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        if (_map.TryGetValue(key, out var e))
        {
            if (e.ExpiresAt > DateTimeOffset.UtcNow)
                return Task.FromResult(JsonSerializer.Deserialize<T>(e.Json));
            _map.TryRemove(key, out _);
        }
        return Task.FromResult<T?>(default);
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
    {
        _map.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task<bool> RefreshAsync(string key, TimeSpan ttl, CancellationToken ct = default)
    {
        if (_map.TryGetValue(key, out var e) && e.ExpiresAt > DateTimeOffset.UtcNow)
        {
            _map[key] = e with { ExpiresAt = DateTimeOffset.UtcNow.Add(ttl) };
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }
}
