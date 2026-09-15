namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>
/// 角色：租户内可自定义的权限集合。一个用户可同时拥有多个角色（见 <see cref="UserRoleAssignment"/>），
/// 实际权限＝其名下所有角色权限的并集。
/// 每个租户创建时会自动植入三个系统角色（员工/处理人员/管理员，<see cref="IsSystem"/>=true），
/// 对应现有 <see cref="UserRole"/> 枚举的三档，权限勾选与其原本行为完全一致；系统角色不可删除，
/// 但权限勾选、名称都可以改。租户管理员也可以另外新建自定义角色。
/// </summary>
public class Role : ITenantScoped
{
    public long Id { get; set; }
    public long TenantId { get; set; }

    /// <summary>系统角色固定为 "employee"/"handler"/"admin"；自定义角色任取。租户内唯一。</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>系统预置角色，不可删除（对应老的 UserRole 枚举三档）。</summary>
    public bool IsSystem { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
    public ICollection<UserRoleAssignment> UserAssignments { get; set; } = new List<UserRoleAssignment>();
}
