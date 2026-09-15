namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>租户：内网门户的多租户隔离单元（一个公司/组织/独立部署单位）。</summary>
public class Tenant
{
    public long Id { get; set; }

    /// <summary>租户代码（登录、绑定时使用的短标识，全局唯一）。</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>标记需要按租户隔离的实体。所有查询自动按当前租户过滤，写入自动打标。</summary>
public interface ITenantScoped
{
    long TenantId { get; set; }
}
