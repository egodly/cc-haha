using Intranet.Portal.Api.Auth;
using Intranet.Portal.Api.Contracts;
using Intranet.Portal.Api.Infrastructure.Data;

namespace Intranet.Portal.Api.Features;

/// <summary>员工/部门管理（管理员）。权限由后台统一管理。</summary>
public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin").WithTags("Admin").RequireAuthorization();

        // 待审核 / 全部用户
        g.MapGet("/users", async (ICurrentUser me, AppDbContext db, UserStatus? status, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var q = db.Users.Include(u => u.Department).AsQueryable();
            if (status is not null) q = q.Where(u => u.Status == status);
            var users = await q.OrderByDescending(u => u.CreatedAt).ToListAsync(ct);
            return Results.Ok(users.Select(u => new UserAdminDto(
                u.Id, u.Name, u.EmployeeNo, u.Email, u.Department?.Name, u.Role, u.Status, u.CreatedAt)));
        });

        // 邀请（预置员工，等待其小程序绑定）
        g.MapPost("/users/invite", async (InviteUserRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var user = new User
            {
                Name = req.Name,
                EmployeeNo = req.EmployeeNo,
                Email = req.Email,
                DepartmentId = req.DepartmentId,
                Role = req.Role,
                Status = UserStatus.Pending,
            };
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            await RbacSeeder.SyncLegacyRoleAsync(db, user, ct);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/admin/users/{user.Id}", new { user.Id });
        });

        // 审核通过
        g.MapPost("/users/{id:long}/approve", async (long id, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (u is null) return Results.NotFound();
            u.Status = UserStatus.Active;
            u.BoundAt ??= DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 停用
        g.MapPost("/users/{id:long}/disable", async (long id, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (u is null) return Results.NotFound();
            u.Status = UserStatus.Disabled;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 设置角色
        g.MapPost("/users/{id:long}/role", async (long id, SetRoleRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (u is null) return Results.NotFound();
            u.Role = req.Role;
            // 老的单角色枚举变了，同步一下新 RBAC 那边对应的系统角色分配（employee/handler/admin），
            // 不影响管理员后续在新系统里额外挂给这个用户的自定义角色。
            await RbacSeeder.SyncLegacyRoleAsync(db, u, ct);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 部门（当前租户，需登录；匿名的绑定表单请用 /api/public/tenants/{code}/departments）
        g.MapGet("/departments", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Departments.OrderBy(d => d.Name)
                .Select(d => new { d.Id, d.Name }).ToListAsync(ct)));

        g.MapPost("/departments", async (CreateDepartmentRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            if (await db.Departments.AnyAsync(d => d.Name == req.Name, ct))
                return Results.Conflict(new { message = "部门已存在" });
            var d = new Department { Name = req.Name };
            db.Departments.Add(d);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/admin/departments/{d.Id}", new { d.Id, d.Name });
        });
    }
}

public record CreateDepartmentRequest(string Name);
