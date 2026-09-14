namespace IntranetFeedback.Api.Infrastructure.Sessions;

/// <summary>
/// 带 TTL 的临时键值存储，用于登录二维码与会话凭证等短时状态。
/// 生产环境使用 Redis；未配置 Redis 时回退到进程内实现（仅单实例开发用）。
/// </summary>
public interface ITempStore
{
    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default);
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>续期：键存在则刷新 TTL 并返回 true。</summary>
    Task<bool> RefreshAsync(string key, TimeSpan ttl, CancellationToken ct = default);
}
