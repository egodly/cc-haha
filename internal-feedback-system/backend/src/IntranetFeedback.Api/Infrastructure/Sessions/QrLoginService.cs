using System.Security.Cryptography;

namespace IntranetFeedback.Api.Infrastructure.Sessions;

/// <summary>登录二维码会话数据（存于临时存储）。</summary>
public class QrSession
{
    public string Token { get; set; } = string.Empty;
    public QrSessionStatus Status { get; set; } = QrSessionStatus.Pending;
    /// <summary>确认登录的员工 Id（扫码确认后写入）。</summary>
    public long? UserId { get; set; }
    /// <summary>请求二维码的入口（Desktop / Extension）。</summary>
    public EntryChannel Channel { get; set; } = EntryChannel.Desktop;
    public string? DeviceInfo { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// 电脑端/插件的扫码登录：二维码短时有效、一次性使用。
/// 电脑显示二维码 → 小程序扫码(scan) → 员工确认(confirm) → 电脑轮询拿到令牌。
/// </summary>
public class QrLoginService
{
    private readonly ITempStore _store;
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(2);

    public QrLoginService(ITempStore store) => _store = store;

    private static string Key(string token) => $"qr:{token}";

    public async Task<QrSession> CreateAsync(EntryChannel channel, string? deviceInfo, CancellationToken ct = default)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var session = new QrSession { Token = token, Channel = channel, DeviceInfo = deviceInfo };
        await _store.SetAsync(Key(token), session, Ttl, ct);
        return session;
    }

    public Task<QrSession?> GetAsync(string token, CancellationToken ct = default)
        => _store.GetAsync<QrSession>(Key(token), ct);

    public async Task<bool> MarkScannedAsync(string token, CancellationToken ct = default)
    {
        var s = await GetAsync(token, ct);
        if (s is null || s.Status != QrSessionStatus.Pending) return false;
        s.Status = QrSessionStatus.Scanned;
        await _store.SetAsync(Key(token), s, Ttl, ct);
        return true;
    }

    public async Task<bool> ConfirmAsync(string token, long userId, CancellationToken ct = default)
    {
        var s = await GetAsync(token, ct);
        if (s is null || (s.Status != QrSessionStatus.Scanned && s.Status != QrSessionStatus.Pending))
            return false;
        s.Status = QrSessionStatus.Confirmed;
        s.UserId = userId;
        await _store.SetAsync(Key(token), s, Ttl, ct);
        return true;
    }

    /// <summary>一次性消费：确认后电脑端换取令牌时调用，取走并删除。</summary>
    public async Task<QrSession?> ConsumeConfirmedAsync(string token, CancellationToken ct = default)
    {
        var s = await GetAsync(token, ct);
        if (s is null || s.Status != QrSessionStatus.Confirmed || s.UserId is null) return null;
        await _store.RemoveAsync(Key(token), ct);
        return s;
    }

    public Task CancelAsync(string token, CancellationToken ct = default) => _store.RemoveAsync(Key(token), ct);
}
