using Intranet.Portal.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore.Design;

namespace Intranet.Portal.Api.Infrastructure.Data;

/// <summary>
/// 仅供 `dotnet ef migrations` 等设计期工具使用：在没有真正 HTTP 请求（因此没有租户上下文）
/// 的情况下构造出一个可用于生成迁移脚本的 AppDbContext。不参与运行时。
/// 连接串随便填，生成迁移不需要真的连上数据库。
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseMySql(
            "Server=localhost;Port=3306;Database=intranet_portal;User=root;Password=root;",
            new MySqlServerVersion(new Version(8, 4, 0)));
        return new AppDbContext(optionsBuilder.Options, new DesignTimeTenantContext());
    }

    private sealed class DesignTimeTenantContext : ITenantContext
    {
        public long TenantId => 0;
    }
}
