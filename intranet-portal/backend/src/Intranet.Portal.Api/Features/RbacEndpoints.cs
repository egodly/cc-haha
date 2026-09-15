using Intranet.Portal.Api.Auth;
using Intranet.Portal.Api.Contracts;
using Intranet.Portal.Api.Infrastructure.Data;
using Intranet.Portal.Api.Services;

namespace Intranet.Portal.Api.Features;

/// <summary>
/// 模块 / 权限 / 角色管理（RBAC 地基本身）。全部要求 admin:role:manage 权限——
/// 这是本次新增的第一批真正"查权限表"而不是写死 IsAdmin/IsHandler 的端点，
/// 其余既有端点（Ticket/Admin/Stats/Platform）暂不改动，保持现有前端零改动可用。
/// </summary>
public static class RbacEndpoints
{
    public static void MapRbacEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin").WithTags("Rbac").RequireAuthorization();

        // ---- 模块 ----
        g.MapGet("/modules", async (ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var modules = await db.Modules.OrderBy(m => m.SortOrder).ToListAsync(ct);
            var overrides = await db.TenantModules.ToDictionaryAsync(tm => tm.ModuleCode, tm => tm.IsEnabled, ct);
            return Results.Ok(modules.Select(m => new ModuleDto(
                m.Code, m.Name, m.IsSystem, m.SortOrder,
                overrides.TryGetValue(m.Code, out var enabled) ? enabled : true)));
        });

        g.MapPost("/modules/{code}/toggle", async (
            string code, ToggleModuleRequest req, ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var module = await db.Modules.FindAsync([code], ct);
            if (module is null) return Results.NotFound();
            if (module.IsSystem) return Results.BadRequest(new { message = "系统内置模块不可关闭" });

            var tm = await db.TenantModules.FirstOrDefaultAsync(x => x.ModuleCode == code, ct);
            if (tm is null) db.TenantModules.Add(new TenantModule { ModuleCode = code, IsEnabled = req.IsEnabled });
            else tm.IsEnabled = req.IsEnabled;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // ---- 权限目录（只读，供角色管理界面渲染勾选树） ----
        g.MapGet("/permissions", async (ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var list = await db.Permissions.OrderBy(p => p.ModuleCode).ThenBy(p => p.Code).ToListAsync(ct);
            return Results.Ok(list.Select(p => new PermissionDto(p.Code, p.Name, p.ModuleCode)));
        });

        // ---- 角色 ----
        g.MapGet("/roles", async (ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var roles = await db.Roles.Include(r => r.Permissions).Include(r => r.UserAssignments)
                .OrderBy(r => r.Id).ToListAsync(ct);
            return Results.Ok(roles.Select(ToDto));
        });

        g.MapPost("/roles", async (CreateRoleRequest req, ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(req.Name)) return Results.BadRequest(new { message = "缺少角色名称" });

            var role = new Role { Code = $"custom_{Guid.NewGuid():N}"[..15], Name = req.Name.Trim(), IsSystem = false };
            db.Roles.Add(role);
            await db.SaveChangesAsync(ct); // 先拿到 Id 再挂权限

            await ReplacePermissionsAsync(db, role.Id, req.PermissionCodes, ct);
            await db.SaveChangesAsync(ct);

            var saved = await db.Roles.Include(r => r.Permissions).FirstAsync(r => r.Id == role.Id, ct);
            return Results.Created($"/api/admin/roles/{role.Id}", ToDto(saved));
        });

        g.MapPut("/roles/{id:long}", async (
            long id, UpdateRoleRequest req, ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var role = await db.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == id, ct);
            if (role is null) return Results.NotFound();

            if (!string.IsNullOrWhiteSpace(req.Name)) role.Name = req.Name.Trim();
            await ReplacePermissionsAsync(db, role.Id, req.PermissionCodes, ct, role.Permissions);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        g.MapDelete("/roles/{id:long}", async (long id, ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == id, ct);
            if (role is null) return Results.NotFound();
            if (role.IsSystem) return Results.BadRequest(new { message = "系统内置角色不可删除" });

            db.Roles.Remove(role); // 级联删除对应的 RolePermission / UserRoleAssignment
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // ---- 用户的多角色分配 ----
        g.MapGet("/users/{id:long}/roles", async (long id, ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var roleIds = await db.UserRoleAssignments.Where(a => a.UserId == id).Select(a => a.RoleId).ToListAsync(ct);
            var roles = await db.Roles.Include(r => r.Permissions).Include(r => r.UserAssignments)
                .Where(r => roleIds.Contains(r.Id)).ToListAsync(ct);
            return Results.Ok(new UserRolesDto(id, roles.Select(ToDto).ToList()));
        });

        // 覆盖式设置：传什么就是什么，不在列表里的角色会被摘掉
        g.MapPost("/users/{id:long}/roles", async (
            long id, SetUserRolesRequest req, ICurrentUser me, AppDbContext db, IPermissionService perms, CancellationToken ct) =>
        {
            if (!await perms.HasAsync(me.UserId, RbacCatalog.PermAdminRoleManage, ct)) return Results.Forbid();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
            if (user is null) return Results.NotFound();

            // db.Roles 已按当前租户过滤，天然防止把别的租户的角色挂到这个用户身上
            var validRoleIds = await db.Roles.Select(r => r.Id).ToListAsync(ct);
            var roleIds = (req.RoleIds ?? []).Distinct().Where(validRoleIds.Contains).ToHashSet();

            var current = await db.UserRoleAssignments.Where(a => a.UserId == id).ToListAsync(ct);
            db.UserRoleAssignments.RemoveRange(current.Where(a => !roleIds.Contains(a.RoleId)));
            var currentIds = current.Select(a => a.RoleId).ToHashSet();
            foreach (var rid in roleIds.Where(rid => !currentIds.Contains(rid)))
                db.UserRoleAssignments.Add(new UserRoleAssignment { UserId = id, RoleId = rid });

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // ---- 当前用户自己的权限（未来前端渲染菜单/按钮用） ----
        app.MapGet("/api/me/permissions", async (ICurrentUser me, IPermissionService perms, CancellationToken ct) =>
            Results.Ok(await perms.GetAllAsync(me.UserId, ct))
        ).WithTags("Rbac").RequireAuthorization();
    }

    private static async Task ReplacePermissionsAsync(
        AppDbContext db, long roleId, List<string>? requestedCodes, CancellationToken ct,
        ICollection<RolePermission>? loadedExisting = null)
    {
        var validCodes = await db.Permissions.Select(p => p.Code).ToListAsync(ct);
        var codes = (requestedCodes ?? []).Distinct().Where(validCodes.Contains).ToHashSet();

        var existing = loadedExisting ??
            await db.RolePermissions.Where(rp => rp.RoleId == roleId).ToListAsync(ct);

        db.RolePermissions.RemoveRange(existing.Where(rp => !codes.Contains(rp.PermissionCode)));
        var existingCodes = existing.Select(rp => rp.PermissionCode).ToHashSet();
        foreach (var code in codes.Where(code => !existingCodes.Contains(code)))
            db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionCode = code });
    }

    private static RoleDto ToDto(Role r) => new(
        r.Id, r.Code, r.Name, r.IsSystem,
        r.Permissions.Select(p => p.PermissionCode).ToList(),
        r.UserAssignments.Count);
}
