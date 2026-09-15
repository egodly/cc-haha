namespace Intranet.Portal.Api.Infrastructure.Data;

/// <summary>
/// 幂等地把 <see cref="RbacCatalog"/> 里的模块/权限目录、每个租户的系统角色种进数据库，
/// 并把还没有任何角色分配的用户按其旧 <see cref="UserRole"/> 枚举回填一条对应分配。
/// 全程 <c>IgnoreQueryFilters()</c>：这里没有 HTTP 请求、租户上下文为 0，走法和
/// <see cref="DbInitializer"/> 一致（它自己的注释也是这么说的）。
/// </summary>
public static class RbacSeeder
{
    /// <summary>启动时整体跑一遍：目录 + 全部租户的系统角色 + 用户回填。幂等，可反复执行。</summary>
    public static async Task RunAsync(AppDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await EnsureCatalogAsync(db, ct);

        var tenantIds = await db.Tenants.Select(t => t.Id).ToListAsync(ct);
        foreach (var tenantId in tenantIds)
            await EnsureTenantRolesAsync(db, tenantId, ct);

        var backfilled = await BackfillUserAssignmentsAsync(db, ct);
        if (backfilled > 0)
            logger.LogInformation("RBAC：已为 {Count} 个尚无角色分配的用户按旧角色回填。", backfilled);
    }

    /// <summary>模块 + 权限点目录（全局，不分租户）。</summary>
    public static async Task EnsureCatalogAsync(AppDbContext db, CancellationToken ct = default)
    {
        foreach (var (code, name, isSystem, sortOrder) in RbacCatalog.Modules)
        {
            var m = await db.Modules.FindAsync([code], ct);
            if (m is null)
                db.Modules.Add(new Module { Code = code, Name = name, IsSystem = isSystem, SortOrder = sortOrder });
            else
            {
                m.Name = name;
                m.IsSystem = isSystem;
                m.SortOrder = sortOrder;
            }
        }
        await db.SaveChangesAsync(ct);

        foreach (var (code, name, moduleCode) in RbacCatalog.Permissions)
        {
            var p = await db.Permissions.FindAsync([code], ct);
            if (p is null)
                db.Permissions.Add(new Permission { Code = code, Name = name, ModuleCode = moduleCode });
            else
            {
                p.Name = name;
                p.ModuleCode = moduleCode;
            }
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// 给一个租户植入三个系统角色（员工/处理人员/管理员），权限勾选按 RbacCatalog.SystemRoles。
    /// 已存在则跳过（不覆盖管理员后续手动调整过的权限勾选——系统角色只在"首次创建"时写权限，
    /// 之后由 RbacEndpoints 的角色管理接口维护）。
    /// </summary>
    public static async Task EnsureTenantRolesAsync(AppDbContext db, long tenantId, CancellationToken ct = default)
    {
        var existing = await db.Roles.IgnoreQueryFilters()
            .Where(r => r.TenantId == tenantId && r.IsSystem)
            .Select(r => r.Code)
            .ToListAsync(ct);

        foreach (var (code, name, permissions) in RbacCatalog.SystemRoles)
        {
            if (existing.Contains(code)) continue;

            var role = new Role { TenantId = tenantId, Code = code, Name = name, IsSystem = true };
            db.Roles.Add(role);
            await db.SaveChangesAsync(ct); // 先拿到 Id 再挂权限

            foreach (var permCode in permissions)
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionCode = permCode });
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>把还没有任何 UserRoleAssignment 的用户，按其旧 Role 枚举分配到对应的租户系统角色。</summary>
    public static async Task<int> BackfillUserAssignmentsAsync(AppDbContext db, CancellationToken ct = default)
    {
        var usersWithoutRoles = await db.Users.IgnoreQueryFilters()
            .Where(u => !u.RoleAssignments.Any())
            .ToListAsync(ct);
        if (usersWithoutRoles.Count == 0) return 0;

        var roleCache = new Dictionary<(long TenantId, string Code), long>();

        foreach (var user in usersWithoutRoles)
        {
            var code = user.Role switch
            {
                UserRole.Admin => RbacCatalog.RoleAdmin,
                UserRole.Handler => RbacCatalog.RoleHandler,
                _ => RbacCatalog.RoleEmployee,
            };

            var key = (user.TenantId, code);
            if (!roleCache.TryGetValue(key, out var roleId))
            {
                var role = await db.Roles.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(r => r.TenantId == user.TenantId && r.Code == code, ct);
                if (role is null) continue; // 租户角色还没种出来（理论上不会发生，跑过 EnsureTenantRolesAsync 之后）
                roleId = role.Id;
                roleCache[key] = roleId;
            }

            db.UserRoleAssignments.Add(new UserRoleAssignment { UserId = user.Id, RoleId = roleId });
        }

        await db.SaveChangesAsync(ct);
        return usersWithoutRoles.Count;
    }

    /// <summary>
    /// 给单个用户按其当前 <see cref="User.Role"/> 枚举同步一条系统角色分配（employee/handler/admin 三选一），
    /// 用户创建、改角色时调用，保证新老两套系统的"基础角色"部分始终一致（升级/降级都会互斥切换，
    /// 不会留下过期的高权限系统角色）。不影响管理员后续在新系统里额外挂给这个用户的自定义角色。
    /// 只修改 ChangeTracker，不调用 SaveChangesAsync，由调用方统一保存。
    /// 走的是当前请求的租户上下文（正常查询过滤器），必须在已知 <c>user.TenantId</c> 之后调用
    /// （新建用户要先 SaveChangesAsync 一次让 TenantId 被自动打标）。
    /// </summary>
    public static async Task SyncLegacyRoleAsync(AppDbContext db, User user, CancellationToken ct = default)
    {
        var targetCode = user.Role switch
        {
            UserRole.Admin => RbacCatalog.RoleAdmin,
            UserRole.Handler => RbacCatalog.RoleHandler,
            _ => RbacCatalog.RoleEmployee,
        };

        var systemRoles = await db.Roles
            .Where(r => r.TenantId == user.TenantId && r.IsSystem)
            .ToListAsync(ct);
        var target = systemRoles.FirstOrDefault(r => r.Code == targetCode);
        if (target is null) return; // 租户系统角色还没种出来（理论上不会发生），跳过，下次启动会回填

        var systemRoleIds = systemRoles.Select(r => r.Id).ToHashSet();
        var current = await db.UserRoleAssignments
            .Where(a => a.UserId == user.Id && systemRoleIds.Contains(a.RoleId))
            .ToListAsync(ct);

        db.UserRoleAssignments.RemoveRange(current.Where(a => a.RoleId != target.Id));
        if (!current.Any(a => a.RoleId == target.Id))
            db.UserRoleAssignments.Add(new UserRoleAssignment { UserId = user.Id, RoleId = target.Id });
    }
}
