using Intranet.Portal.Api.Contracts;

namespace Intranet.Portal.Api.Services;

/// <summary>实体 → DTO 映射。附件以鉴权下载地址暴露，不直出存储键。</summary>
public static class Mapping
{
    public static UserSummary ToSummary(this User u) =>
        new(u.Id, u.Name, u.EmployeeNo, u.Department?.Name, u.Role, u.IsPlatformAdmin);

    public static AttachmentDto ToDto(this Attachment a) =>
        new(a.Id, a.FileName, a.ContentType, a.Size, $"/api/attachments/{a.Id}");

    public static TicketListItem ToListItem(this Ticket t) =>
        new(t.Id, t.Code, t.Title, t.Type, t.Status, t.Priority, t.Impact, t.Channel,
            t.Reporter!.ToSummary(), t.Assignee?.ToSummary(), t.CreatedAt, t.UpdatedAt);

    public static TicketEventDto ToDto(this TicketEvent e) =>
        new(e.Id, e.Type, e.Author!.ToSummary(), e.Content, e.FromStatus, e.ToStatus,
            e.IsInternal, e.CreatedAt, e.Attachments.Select(a => a.ToDto()).ToList());

    /// <summary>
    /// 详情映射。<paramref name="includeInternal"/> 为 false 时过滤内部记录，
    /// 供员工端使用（客户号码等敏感补充字段也应据权限裁剪，见 Features 层）。
    /// </summary>
    public static TicketDetailDto ToDetail(this Ticket t, bool includeInternal)
    {
        var events = t.Events
            .Where(e => includeInternal || !e.IsInternal)
            .OrderBy(e => e.CreatedAt)
            .Select(e => e.ToDto())
            .ToList();

        return new TicketDetailDto(
            t.Id, t.Code, t.Title, t.Type, t.Description, t.Status, t.Priority, t.Impact, t.Channel,
            t.Reporter!.ToSummary(), t.Assignee?.ToSummary(), t.DepartmentName,
            t.VendorTicketNo, t.Resolution, t.PageUrl, t.PageTitle, t.DuplicateOfId,
            t.ReadExtraFields(), t.CreatedAt, t.UpdatedAt, t.ResolvedAt, t.ClosedAt,
            t.Attachments.Where(a => a.TicketEventId == null).Select(a => a.ToDto()).ToList(),
            events);
    }
}
