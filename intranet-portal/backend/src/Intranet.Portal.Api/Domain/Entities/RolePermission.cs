namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>角色—权限关联（多对多）。</summary>
public class RolePermission
{
    public long RoleId { get; set; }
    public Role? Role { get; set; }

    public string PermissionCode { get; set; } = string.Empty;
    public Permission? Permission { get; set; }
}
