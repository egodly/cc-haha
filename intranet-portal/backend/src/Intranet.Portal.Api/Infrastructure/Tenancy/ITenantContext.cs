using System.Security.Claims;

namespace Intranet.Portal.Api.Infrastructure.Tenancy;

/// <summary>当前请求的租户上下文（从 JWT 的 tid claim 解析）。未认证请求为 0。</summary>
public interface ITenantContext
{
    long TenantId { get; }
}

public class TenantContext : ITenantContext
{
    public const string TenantIdClaim = "tid";

    public long TenantId { get; }

    public TenantContext(IHttpContextAccessor accessor)
    {
        var raw = accessor.HttpContext?.User?.FindFirstValue(TenantIdClaim);
        TenantId = long.TryParse(raw, out var id) ? id : 0;
    }
}
