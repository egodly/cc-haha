namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>部门。</summary>
public class Department : ITenantScoped
{
    public long Id { get; set; }
    public long TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<User> Users { get; set; } = new List<User>();
}
