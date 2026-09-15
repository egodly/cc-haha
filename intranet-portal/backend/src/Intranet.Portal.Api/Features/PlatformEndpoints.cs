using Intranet.Portal.Api.Auth;
using Intranet.Portal.Api.Contracts;
using Intranet.Portal.Api.Infrastructure.Data;

namespace Intranet.Portal.Api.Features;

/// <summary>平台级：租户管理（仅平台管理员）+ 面向绑定表单的公开只读接口。</summary>
public static class PlatformEndpoints
{
    public static void MapPlatformEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/platform").WithTags("Platform").RequireAuthorization();

        // 租户列表
        g.MapGet("/tenants", async (ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsPlatformAdmin) return Results.Forbid();
            var tenants = await db.Tenants.OrderBy(t => t.Code).ToListAsync(ct);
            return Results.Ok(tenants.Select(t => new TenantDto(t.Id, t.Code, t.Name, t.IsActive, t.CreatedAt)));
        });

        // 创建租户 + 首位租户管理员
        g.MapPost("/tenants", async (CreateTenantRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsPlatformAdmin) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.AdminAccount))
                return Results.BadRequest(new { message = "缺少租户代码或管理员账号" });
            if (await db.Tenants.AnyAsync(t => t.Code == req.Code, ct))
                return Results.Conflict(new { message = "租户代码已存在" });

            var tenant = new Tenant { Code = req.Code.Trim(), Name = req.Name, IsActive = true };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(ct);

            // 新租户先种好三个系统角色（员工/处理人员/管理员），下面创建的首位管理员才有角色可挂
            await RbacSeeder.EnsureTenantRolesAsync(db, tenant.Id, ct);

            var admin = new User
            {
                TenantId = tenant.Id,
                Name = string.IsNullOrWhiteSpace(req.AdminName) ? "租户管理员" : req.AdminName!,
                EmployeeNo = req.AdminAccount.Trim(),
                Role = UserRole.Admin,
                Status = UserStatus.Active,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.AdminPassword),
                BoundAt = DateTimeOffset.UtcNow,
            };
            db.Users.Add(admin);
            await db.SaveChangesAsync(ct);
            await RbacSeeder.SyncLegacyRoleAsync(db, admin, ct);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/platform/tenants/{tenant.Id}",
                new TenantDto(tenant.Id, tenant.Code, tenant.Name, tenant.IsActive, tenant.CreatedAt));
        });

        // 启用 / 停用租户
        g.MapPost("/tenants/{id:long}/active", async (long id, ToggleActiveRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsPlatformAdmin) return Results.Forbid();
            var t = await db.Tenants.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();
            t.IsActive = req.IsActive;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // ---- 公开只读：供绑定/登录表单获取租户下的部门 ----
        app.MapGet("/api/public/tenants/{code}/departments", async (string code, AppDbContext db, CancellationToken ct) =>
        {
            var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Code == code && t.IsActive, ct);
            if (tenant is null) return Results.NotFound();
            var depts = await db.Departments.IgnoreQueryFilters()
                .Where(d => d.TenantId == tenant.Id)
                .OrderBy(d => d.Name)
                .Select(d => new { d.Id, d.Name })
                .ToListAsync(ct);
            return Results.Ok(new { tenant = new { tenant.Code, tenant.Name }, departments = depts });
        }).WithTags("Platform").AllowAnonymous();
    }
}

public record ToggleActiveRequest(bool IsActive);
