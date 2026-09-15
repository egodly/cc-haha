namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>
/// 业务模块目录（如 ticket/admin/platform/stats）。系统级，不分租户。
/// 菜单与权限点按模块归组；租户可通过 <see cref="TenantModule"/> 按需启停（系统模块不可关闭）。
/// </summary>
public class Module
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>系统内置模块（ticket/admin/platform/stats），不可删除。</summary>
    public bool IsSystem { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>租户对某个模块的启用状态。未出现记录视为使用模块默认启用状态。</summary>
public class TenantModule : ITenantScoped
{
    public long TenantId { get; set; }
    public string ModuleCode { get; set; } = string.Empty;
    public Module? Module { get; set; }
    public bool IsEnabled { get; set; } = true;
}
