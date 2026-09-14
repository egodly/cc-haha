namespace Intranet.Portal.Api.Infrastructure.Data;

public static class DbInitializer
{
    /// <summary>
    /// 开发/首次启动：确保数据库结构存在并植入默认租户、平台管理员与部门。
    /// 生产环境应改用 EF Core 迁移（dotnet ef migrations add / database update）。
    /// 注意：初始化无 HTTP 上下文（租户上下文为 0），故显式设置 TenantId 并忽略查询过滤器。
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider sp, IConfiguration cfg, ILogger logger)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.EnsureCreatedAsync();

        var tenantCode = cfg["Seed:TenantCode"] ?? "default";
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Code == tenantCode);
        if (tenant is null)
        {
            tenant = new Tenant { Code = tenantCode, Name = cfg["Seed:TenantName"] ?? "默认租户", IsActive = true };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
        }

        if (!await db.Departments.IgnoreQueryFilters().AnyAsync(d => d.TenantId == tenant.Id))
        {
            db.Departments.AddRange(
                new Department { TenantId = tenant.Id, Name = "IT 支持" },
                new Department { TenantId = tenant.Id, Name = "行政" },
                new Department { TenantId = tenant.Id, Name = "销售" });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.IgnoreQueryFilters().AnyAsync(u => u.TenantId == tenant.Id && u.Role == UserRole.Admin))
        {
            var pwd = cfg["Seed:AdminPassword"] ?? "Admin@123";
            db.Users.Add(new User
            {
                TenantId = tenant.Id,
                Name = "系统管理员",
                EmployeeNo = "admin",
                Email = "admin@local",
                Role = UserRole.Admin,
                IsPlatformAdmin = true,
                Status = UserStatus.Active,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(pwd),
                BoundAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
            logger.LogInformation(
                "已创建默认租户 {Tenant} 及平台管理员 admin（初始密码见 Seed:AdminPassword，默认 Admin@123，请尽快修改）。",
                tenant.Code);
        }
    }
}
