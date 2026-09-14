namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>工单时间线上的一条事件：留言、补充、状态变更、处理记录等。</summary>
public class TicketEvent : ITenantScoped
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    public long TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    public TicketEventType Type { get; set; }

    public long AuthorId { get; set; }
    public User? Author { get; set; }

    public string? Content { get; set; }

    // 状态变更时记录前后状态
    public TicketStatus? FromStatus { get; set; }
    public TicketStatus? ToStatus { get; set; }

    /// <summary>
    /// 内部记录：处理人员的排查过程等，员工不可见；员工可见的回复设为 false。
    /// </summary>
    public bool IsInternal { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
