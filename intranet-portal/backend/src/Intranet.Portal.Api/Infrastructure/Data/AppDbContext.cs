using Intranet.Portal.Api.Infrastructure.Tenancy;

namespace Intranet.Portal.Api.Infrastructure.Data;

public class AppDbContext : DbContext
{
    private readonly long _tenantId;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options)
        => _tenantId = tenant.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();
    public DbSet<Attachment> Attachments => Set<Attachment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Tenant>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(128).IsRequired();
        });

        b.Entity<Department>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(128).IsRequired();
            // 租户内部门名唯一
            e.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            e.HasQueryFilter(x => x.TenantId == _tenantId);
        });

        b.Entity<User>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(128).IsRequired();
            e.Property(x => x.EmployeeNo).HasMaxLength(64);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.WeChatOpenId).HasMaxLength(128);
            // openId 全局唯一（一个微信身份对应一个用户），便于小程序登录反查租户
            // MySQL 的唯一索引将多个 NULL 视为互不相等，故可对可空列建唯一索引
            e.HasIndex(x => x.WeChatOpenId).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.EmployeeNo });
            e.HasOne(x => x.Department)
                .WithMany(d => d.Users)
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(x => x.TenantId == _tenantId);
        });

        b.Entity<Ticket>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(48).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            e.Property(x => x.Title).HasMaxLength(256).IsRequired();
            e.Property(x => x.Description).HasColumnType("text");
            e.Property(x => x.ExtraFieldsJson).HasColumnType("json");
            e.Property(x => x.VendorTicketNo).HasMaxLength(128);
            e.Property(x => x.PageUrl).HasMaxLength(2048);
            e.Property(x => x.PageTitle).HasMaxLength(512);
            e.Property(x => x.DepartmentName).HasMaxLength(128);
            e.Property(x => x.Resolution).HasColumnType("text");

            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => x.ReporterId);
            e.HasIndex(x => x.AssigneeId);
            e.HasIndex(x => x.CreatedAt);

            e.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssigneeId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.DuplicateOf).WithMany().HasForeignKey(x => x.DuplicateOfId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.TenantId == _tenantId);
        });

        b.Entity<TicketEvent>(e =>
        {
            e.Property(x => x.Content).HasColumnType("text");
            e.HasIndex(x => x.TicketId);
            e.HasOne(x => x.Ticket).WithMany(t => t.Events).HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.TenantId == _tenantId);
        });

        b.Entity<Attachment>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(512).IsRequired();
            e.Property(x => x.StorageKey).HasMaxLength(512).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(256);
            e.HasIndex(x => x.TicketId);
            e.HasIndex(x => x.TicketEventId);
            e.HasOne(x => x.Ticket).WithMany(t => t.Attachments).HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.TicketEvent).WithMany(ev => ev.Attachments).HasForeignKey(x => x.TicketEventId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Uploader).WithMany().HasForeignKey(x => x.UploaderId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.TenantId == _tenantId);
        });
    }

    // 写入时自动为租户实体打上当前租户标记（未认证/后台任务 _tenantId=0 时不覆盖，需显式设置）
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampTenant();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        StampTenant();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    private void StampTenant()
    {
        if (_tenantId <= 0) return;
        foreach (var entry in ChangeTracker.Entries<ITenantScoped>())
            if (entry.State == EntityState.Added && entry.Entity.TenantId == 0)
                entry.Entity.TenantId = _tenantId;
    }
}
