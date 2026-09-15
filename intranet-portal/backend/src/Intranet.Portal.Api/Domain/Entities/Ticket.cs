using System.Text.Json;

namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>工单：三个入口提交的问题进入同一工单中心。</summary>
public class Ticket : ITenantScoped
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    /// <summary>面向人的工单号，如 IT-20260914-0007（租户内唯一）。</summary>
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public TicketType Type { get; set; }

    public string Description { get; set; } = string.Empty;

    public ImpactLevel Impact { get; set; } = ImpactLevel.Normal;

    public TicketStatus Status { get; set; } = TicketStatus.Pending;

    public TicketPriority Priority { get; set; } = TicketPriority.Normal;

    public EntryChannel Channel { get; set; }

    // 提交人 & 部门快照（自动记录）
    public long ReporterId { get; set; }
    public User? Reporter { get; set; }
    public long? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }

    // 分配
    public long? AssigneeId { get; set; }
    public User? Assignee { get; set; }

    /// <summary>服务商工单号（对接服务商追责）。</summary>
    public string? VendorTicketNo { get; set; }

    /// <summary>解决方案概述。</summary>
    public string? Resolution { get; set; }

    // 网页 / 插件采集信息（也可用于业务系统类问题）
    public string? PageUrl { get; set; }
    public string? PageTitle { get; set; }

    /// <summary>关联重复问题：指向主工单，用于集中跟进共同故障。</summary>
    public long? DuplicateOfId { get; set; }
    public Ticket? DuplicateOf { get; set; }

    /// <summary>
    /// 按问题类型的补充字段，以 JSON 保存（如 Webex 通话时间、对方号码、设备、诈骗标记；
    /// 网页系统的操作步骤；电脑网络的设备、位置、故障现象等）。技术信息允许后补。
    /// </summary>
    public string ExtraFieldsJson { get; set; } = "{}";

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FirstAssignedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }

    public ICollection<TicketEvent> Events { get; set; } = new List<TicketEvent>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    /// <summary>读取/写入补充字段的便捷视图（不映射到列）。</summary>
    public Dictionary<string, string?> ReadExtraFields()
    {
        if (string.IsNullOrWhiteSpace(ExtraFieldsJson)) return new();
        return JsonSerializer.Deserialize<Dictionary<string, string?>>(ExtraFieldsJson) ?? new();
    }

    public void WriteExtraFields(Dictionary<string, string?>? fields)
        => ExtraFieldsJson = JsonSerializer.Serialize(fields ?? new());
}
