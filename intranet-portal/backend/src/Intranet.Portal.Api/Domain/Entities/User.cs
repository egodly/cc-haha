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
