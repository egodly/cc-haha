namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>员工账号。首次使用小程序，通过公司邀请或管理员审核绑定员工身份。</summary>
public class User : ITenantScoped
{
    public long Id { get; set; }

    /// <summary>所属租户。</summary>
    public long TenantId { get; set; }

    /// <summary>平台管理员：可跨租户管理租户（区别于租户内的业务管理员 Role=Admin）。</summary>
    public bool IsPlatformAdmin { get; set; }

    /// <summary>工号（邀请时预置，可空）。</summary>
    public string? EmployeeNo { get; set; }

    /// <summary>
    /// 多角色分配（新的权限地基，见 <see cref="Entities.UserRoleAssignment"/>）。
    /// 与下面的 <see cref="Role"/> 并存：Role 是老的写死三档，驱动现有前端未改动前的既有行为；
    /// RoleAssignments 是新的、可自定义、可多选的角色，驱动新增的 RBAC 管理接口。
    /// 迁移时会把每个用户按旧 Role 反向种一条对应的角色分配，两边初始保持一致。
    /// </summary>
    public ICollection<UserRoleAssignment> RoleAssignments { get; set; } = new List<UserRoleAssignment>();

    public string Name { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public long? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public UserRole Role { get; set; } = UserRole.Employee;

    public UserStatus Status { get; set; } = UserStatus.Pending;

    /// <summary>微信小程序 openId，用于小程序登录与身份绑定。</summary>
    public string? WeChatOpenId { get; set; }

    /// <summary>管理员/处理人员的兜底密码登录（员工可为空，走小程序绑定）。</summary>
    public string? PasswordHash { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? BoundAt { get; set; }
}
