using IntranetFeedback.Api.Auth;
using IntranetFeedback.Api.Contracts;
using IntranetFeedback.Api.Infrastructure.Data;

namespace IntranetFeedback.Api.Services;

/// <summary>工单核心业务：创建、状态流转、权限范围过滤。</summary>
public class TicketService
{
    private readonly AppDbContext _db;
    public TicketService(AppDbContext db) => _db = db;

    // ---- 状态机 ----
    // 待处理 → 处理中 → 等待员工补充／等待服务商 → 待确认 → 已关闭
    private static readonly Dictionary<TicketStatus, TicketStatus[]> StaffTransitions = new()
    {
        [TicketStatus.Pending] = new[] { TicketStatus.InProgress, TicketStatus.WaitingUser, TicketStatus.WaitingVendor, TicketStatus.Closed },
        [TicketStatus.InProgress] = new[] { TicketStatus.WaitingUser, TicketStatus.WaitingVendor, TicketStatus.PendingConfirm, TicketStatus.Closed },
        [TicketStatus.WaitingUser] = new[] { TicketStatus.InProgress, TicketStatus.WaitingVendor, TicketStatus.PendingConfirm },
        [TicketStatus.WaitingVendor] = new[] { TicketStatus.InProgress, TicketStatus.WaitingUser, TicketStatus.PendingConfirm },
        [TicketStatus.PendingConfirm] = new[] { TicketStatus.InProgress, TicketStatus.Closed },
        [TicketStatus.Closed] = Array.Empty<TicketStatus>(),
    };

    public static bool CanStaffTransition(TicketStatus from, TicketStatus to)
        => from != to && StaffTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);

    /// <summary>按角色限定可见范围。</summary>
    public IQueryable<Ticket> ScopedQuery(ICurrentUser me)
    {
        var q = _db.Tickets.AsQueryable();
        return me.Role switch
        {
            UserRole.Admin => q,
            UserRole.Handler => q.Where(t => t.AssigneeId == me.UserId || t.ReporterId == me.UserId),
            _ => q.Where(t => t.ReporterId == me.UserId),
        };
    }

    public bool CanView(ICurrentUser me, Ticket t) => me.Role switch
    {
        UserRole.Admin => true,
        UserRole.Handler => t.AssigneeId == me.UserId || t.ReporterId == me.UserId,
        _ => t.ReporterId == me.UserId,
    };

    /// <summary>生成人类可读工单号：FB-yyyyMMdd-####（当天序号）。</summary>
    public async Task<string> NextCodeAsync(CancellationToken ct)
    {
        var today = DateTimeOffset.UtcNow;
        var start = new DateTimeOffset(today.Year, today.Month, today.Day, 0, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(1);
        var count = await _db.Tickets.CountAsync(t => t.CreatedAt >= start && t.CreatedAt < end, ct);
        return $"FB-{today:yyyyMMdd}-{(count + 1):D4}";
    }

    public async Task<Ticket> CreateAsync(User reporter, CreateTicketRequest req, CancellationToken ct)
    {
        var title = string.IsNullOrWhiteSpace(req.Title)
            ? Truncate(req.Description, 60)
            : req.Title!.Trim();

        var ticket = new Ticket
        {
            Code = await NextCodeAsync(ct),
            Title = string.IsNullOrWhiteSpace(title) ? "(无标题)" : title,
            Type = req.Type,
            Description = req.Description,
            Impact = req.Impact,
            Channel = req.Channel,
            Status = TicketStatus.Pending,
            Priority = TicketPriority.Normal,
            ReporterId = reporter.Id,
            DepartmentId = reporter.DepartmentId,
            DepartmentName = reporter.Department?.Name,
            PageUrl = req.PageUrl,
            PageTitle = req.PageTitle,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        ticket.WriteExtraFields(req.ExtraFields);

        _db.Tickets.Add(ticket);
        _db.TicketEvents.Add(new TicketEvent
        {
            Ticket = ticket,
            Type = TicketEventType.Created,
            AuthorId = reporter.Id,
            Content = "创建工单",
            ToStatus = TicketStatus.Pending,
        });

        await _db.SaveChangesAsync(ct);
        return ticket;
    }

    private static string Truncate(string s, int max)
    {
        s = (s ?? string.Empty).Trim();
        return s.Length <= max ? s : s[..max];
    }
}
