using System.Security.Cryptography;

namespace Intranet.Portal.Api.Infrastructure.Sessions;

/// <summary>服务端会话记录，支持主动注销与到期退出（JWT 校验时核对是否仍存在）。</summary>
public class AuthSession
{
    public string SessionId { get; set; } = string.Empty;
    public long UserId { get; set; }
    public long TenantId { get; set; }
    public EntryChannel Channel { get; set; }
    public string? DeviceInfo { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// 登录会话存储。令牌里携带 sessionId，中间件校验其仍存在，
/// 从而支持“电脑会话到期退出及主动注销”。插件登录后保持会话（滑动续期）。
/// </summary>
public class AuthSessionStore
{
    private readonly ITempStore _store;
    public static readonly TimeSpan Ttl = TimeSpan.FromDays(7);

    public AuthSessionStore(ITempStore store) => _store = store;

    private static string Key(string sessionId) => $"sess:{sessionId}";

    public async Task<AuthSession> CreateAsync(long userId, long tenantId, EntryChannel channel, string? deviceInfo, CancellationToken ct = default)
    {
        var sid = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var s = new AuthSession { SessionId = sid, UserId = userId, TenantId = tenantId, Channel = channel, DeviceInfo = deviceInfo };
        await _store.SetAsync(Key(sid), s, Ttl, ct);
        return s;
    }

    public Task<AuthSession?> GetAsync(string sessionId, CancellationToken ct = default)
        => _store.GetAsync<AuthSession>(Key(sessionId), ct);

    /// <summary>滑动续期，保持会话活跃。</summary>
    public Task<bool> TouchAsync(string sessionId, CancellationToken ct = default)
        => _store.RefreshAsync(Key(sessionId), Ttl, ct);

    public Task RevokeAsync(string sessionId, CancellationToken ct = default)
        => _store.RemoveAsync(Key(sessionId), ct);
}
