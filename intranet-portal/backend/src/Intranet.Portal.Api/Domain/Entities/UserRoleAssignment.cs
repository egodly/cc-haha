namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>用户—角色分配（多对多，一个用户可同时拥有多个角色）。</summary>
public class UserRoleAssignment
{
    public long UserId { get; set; }
    public User? User { get; set; }

    public long RoleId { get; set; }
    public Role? Role { get; set; }

    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;
}
