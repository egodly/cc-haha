namespace Intranet.Portal.Api.Infrastructure.Data;

/// <summary>
/// 权限/模块/系统角色目录：代码写死的"内置清单"，由 <see cref="RbacSeeder"/> 种进数据库。
/// 每一条权限码对应代码里某个端点原来写死的 if 判断，一一对齐，保证迁移后行为不变：
///   - admin:user:manage      原 AdminEndpoints 里用户增删改的 IsAdmin 判断
///   - admin:department:manage 原 AdminEndpoints 部门新建的 IsAdmin 判断
///   - admin:role:manage      新增：管理角色/模块本身（见 RbacEndpoints）
///   - ticket:assign          原 TicketEndpoints 分配/优先级的 IsAdmin 判断
///   - ticket:handle          原 TicketEndpoints 处理相关（处理记录/状态流转/关联重复）的 IsHandler 判断
///   - stats:view             原 StatsEndpoints 的 IsHandler 判断
/// 平台级的"跨租户管理租户"（platform:tenant:manage）不纳入这套租户内角色体系，
/// 仍由现有 User.IsPlatformAdmin 标志控制——两者正交，见 docs/architecture.md。
/// </summary>
public static class RbacCatalog
{
    public static readonly (string Code, string Name, bool IsSystem, int SortOrder)[] Modules =
    [
        ("ticket", "工单", true, 1),
        ("stats", "统计", true, 2),
        ("admin", "员工与权限", true, 3),
        ("platform", "平台", true, 4),
    ];

    public static readonly (string Code, string Name, string ModuleCode)[] Permissions =
    [
        ("ticket:assign", "分配工单 / 设置优先级", "ticket"),
        ("ticket:handle", "处理工单（处理记录、状态流转、关联重复问题）", "ticket"),
        ("stats:view", "查看统计概览", "stats"),
        ("admin:user:manage", "管理员工（邀请、审核、停用、设置角色）", "admin"),
        ("admin:department:manage", "管理部门", "admin"),
        ("admin:role:manage", "管理角色与模块（RBAC 本身）", "admin"),
    ];

    public const string PermTicketAssign = "ticket:assign";
    public const string PermTicketHandle = "ticket:handle";
    public const string PermStatsView = "stats:view";
    public const string PermAdminUserManage = "admin:user:manage";
    public const string PermAdminDepartmentManage = "admin:department:manage";
    public const string PermAdminRoleManage = "admin:role:manage";

    public const string RoleEmployee = "employee";
    public const string RoleHandler = "handler";
    public const string RoleAdmin = "admin";

    /// <summary>租户创建时要植入的系统角色模板：(角色代码, 展示名, 拥有的权限码)。</summary>
    public static readonly (string Code, string Name, string[] Permissions)[] SystemRoles =
    [
        (RoleEmployee, "员工", []),
        (RoleHandler, "处理人员", [PermTicketHandle, PermStatsView]),
        // 管理员＝处理人员权限 + 分配/用户/部门/角色管理，与旧 IsAdmin/IsHandler 的级联语义一致
        (RoleAdmin, "管理员",
            [PermTicketHandle, PermStatsView, PermTicketAssign, PermAdminUserManage, PermAdminDepartmentManage, PermAdminRoleManage]),
    ];
}
