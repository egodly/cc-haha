namespace IntranetFeedback.Api.Infrastructure.Data;

public static class DbInitializer
{
    /// <summary>
    /// 开发/首次启动：确保数据库结构存在并植入默认管理员与部门。
    /// 生产环境应改用 EF Core 迁移（dotnet ef migrations add / database update）。
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider sp, IConfiguration cfg, ILogger logger)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.EnsureCreatedAsync();

        if (!await db.Departments.AnyAsync())
        {
            db.Departments.AddRange(
                new Department { Name = "IT 支持" },
                new Department { Name = "行政" },
                new Department { Name = "销售" });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            var pwd = cfg["Seed:AdminPassword"] ?? "Admin@123";
            db.Users.Add(new User
            {
                Name = "系统管理员",
                EmployeeNo = "admin",
                Email = "admin@local",
                Role = UserRole.Admin,
                Status = UserStatus.Active,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(pwd),
                BoundAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
            logger.LogInformation("已创建默认管理员 admin（初始密码见配置 Seed:AdminPassword，默认 Admin@123，请尽快修改）。");
        }
    }
}
