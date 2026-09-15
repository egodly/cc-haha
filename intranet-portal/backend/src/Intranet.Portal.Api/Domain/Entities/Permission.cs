namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>
/// 权限点目录：代码里各端点显式引用的常量（见 <c>RbacCatalog.Permissions</c>）。
/// 系统内置，不开放新增/删除——新增权限点＝改代码，和现在加一处硬编码判断的成本一致，
/// 但从此权限就是"数据"而不是"埋在方法体里的 if"，角色可以自由勾选、组合。
/// </summary>
public class Permission
{
    /// <summary>格式 "模块:资源:动作"，如 "admin:user:manage"。</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ModuleCode { get; set; } = string.Empty;
    public Module? Module { get; set; }
}
