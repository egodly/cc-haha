namespace Intranet.Portal.Api.Domain.Entities;

/// <summary>附件：私有文件存储，鉴权访问。可先上传，提交工单/事件时再关联。</summary>
public class Attachment : ITenantScoped
{
    public long Id { get; set; }

    public long TenantId { get; set; }

    /// <summary>原始文件名。</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>存储中的对象键（相对私有存储根目录）。</summary>
    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public long Size { get; set; }

    public long UploaderId { get; set; }
    public User? Uploader { get; set; }

    // 关联到工单或某条事件（二者其一）
    public long? TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    public long? TicketEventId { get; set; }
    public TicketEvent? TicketEvent { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
