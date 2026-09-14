using IntranetFeedback.Api.Auth;
using IntranetFeedback.Api.Contracts;
using IntranetFeedback.Api.Infrastructure.Data;
using IntranetFeedback.Api.Services;

namespace IntranetFeedback.Api.Features;

public static class TicketEndpoints
{
    public static void MapTicketEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/tickets").WithTags("Tickets").RequireAuthorization();

        // 创建工单
        g.MapPost("", async (
            CreateTicketRequest req, ICurrentUser me, AppDbContext db, TicketService svc, CancellationToken ct) =>
        {
            var reporter = await db.Users.Include(u => u.Department).FirstOrDefaultAsync(u => u.Id == me.UserId, ct);
            if (reporter is null) return Results.Unauthorized();

            var ticket = await svc.CreateAsync(reporter, req, ct);
            await AttachAsync(db, req.AttachmentIds, me.UserId, ticket.Id, null, ct);

            var full = await LoadFullAsync(db, ticket.Id, ct);
            return Results.Created($"/api/tickets/{ticket.Id}", full!.ToDetail(includeInternal: me.IsHandler));
        });

        // 列表（按角色范围 + 过滤）
        g.MapGet("", async (
            ICurrentUser me, TicketService svc,
            TicketStatus? status, TicketType? type, long? assigneeId, bool? mineReported,
            int page, int pageSize, CancellationToken ct) =>
        {
            page = page <= 0 ? 1 : page;
            pageSize = pageSize is <= 0 or > 100 ? 20 : pageSize;

            var q = svc.ScopedQuery(me)
                .Include(t => t.Reporter).ThenInclude(u => u!.Department)
                .Include(t => t.Assignee).ThenInclude(u => u!.Department)
                .AsQueryable();

            if (status is not null) q = q.Where(t => t.Status == status);
            if (type is not null) q = q.Where(t => t.Type == type);
            if (assigneeId is not null) q = q.Where(t => t.AssigneeId == assigneeId);
            if (mineReported == true) q = q.Where(t => t.ReporterId == me.UserId);

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(t => t.UpdatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            return Results.Ok(new
            {
                total,
                page,
                pageSize,
                items = items.Select(t => t.ToListItem()).ToList(),
            });
        });

        // 详情
        g.MapGet("/{id:long}", async (long id, ICurrentUser me, AppDbContext db, TicketService svc, CancellationToken ct) =>
        {
            var t = await LoadFullAsync(db, id, ct);
            if (t is null) return Results.NotFound();
            if (!svc.CanView(me, t)) return Results.Forbid();
            return Results.Ok(t.ToDetail(includeInternal: me.IsHandler));
        });

        // 新增留言 / 回复 / 补充 / 处理记录
        g.MapPost("/{id:long}/events", async (
            long id, AddEventRequest req, ICurrentUser me, AppDbContext db, TicketService svc, CancellationToken ct) =>
        {
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();
            if (!svc.CanView(me, t)) return Results.Forbid();

            // 员工不能创建内部记录
            var isInternal = req.IsInternal && me.IsHandler;
            var type = req.Type;
            if (!me.IsHandler && type is TicketEventType.HandlingNote or TicketEventType.Resolution)
                type = TicketEventType.Comment;

            var ev = new TicketEvent
            {
                TicketId = t.Id,
                Type = type,
                AuthorId = me.UserId,
                Content = req.Content,
                IsInternal = isInternal,
            };
            db.TicketEvents.Add(ev);

            // 员工补充信息时，若正等待员工补充，则回到处理中
            if (!me.IsHandler && t.Status == TicketStatus.WaitingUser)
            {
                ev.FromStatus = t.Status;
                ev.ToStatus = TicketStatus.InProgress;
                t.Status = TicketStatus.InProgress;
            }
            t.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            await AttachAsync(db, req.AttachmentIds, me.UserId, t.Id, ev.Id, ct);
            var full = await LoadFullAsync(db, t.Id, ct);
            return Results.Ok(full!.ToDetail(includeInternal: me.IsHandler));
        });

        // 分配负责人（管理员）
        g.MapPost("/{id:long}/assign", async (
            long id, AssignRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();

            var assignee = await db.Users.FirstOrDefaultAsync(u => u.Id == req.AssigneeId && u.Status == UserStatus.Active, ct);
            if (assignee is null) return Results.BadRequest(new { message = "负责人不存在或不可用" });

            t.AssigneeId = assignee.Id;
            t.FirstAssignedAt ??= DateTimeOffset.UtcNow;
            if (req.Priority is not null) t.Priority = req.Priority.Value;
            if (t.Status == TicketStatus.Pending) t.Status = TicketStatus.InProgress;
            t.UpdatedAt = DateTimeOffset.UtcNow;

            db.TicketEvents.Add(new TicketEvent
            {
                TicketId = t.Id,
                Type = TicketEventType.Assigned,
                AuthorId = me.UserId,
                Content = $"分配给 {assignee.Name}",
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 设置优先级（管理员）
        g.MapPost("/{id:long}/priority", async (
            long id, SetPriorityRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsAdmin) return Results.Forbid();
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();
            var old = t.Priority;
            t.Priority = req.Priority;
            t.UpdatedAt = DateTimeOffset.UtcNow;
            db.TicketEvents.Add(new TicketEvent
            {
                TicketId = t.Id, Type = TicketEventType.PriorityChanged, AuthorId = me.UserId,
                Content = $"优先级 {old} → {req.Priority}",
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 状态流转（处理人/管理员）
        g.MapPost("/{id:long}/status", async (
            long id, ChangeStatusRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsHandler) return Results.Forbid();
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();
            if (me.Role == UserRole.Handler && t.AssigneeId != me.UserId) return Results.Forbid();
            if (!TicketService.CanStaffTransition(t.Status, req.Status))
                return Results.BadRequest(new { message = $"不允许的状态流转：{t.Status} → {req.Status}" });

            var from = t.Status;
            t.Status = req.Status;
            t.UpdatedAt = DateTimeOffset.UtcNow;
            if (!string.IsNullOrWhiteSpace(req.Resolution)) t.Resolution = req.Resolution;
            if (!string.IsNullOrWhiteSpace(req.VendorTicketNo)) t.VendorTicketNo = req.VendorTicketNo;
            if (req.Status == TicketStatus.PendingConfirm) t.ResolvedAt = DateTimeOffset.UtcNow;
            if (req.Status == TicketStatus.Closed) t.ClosedAt = DateTimeOffset.UtcNow;

            db.TicketEvents.Add(new TicketEvent
            {
                TicketId = t.Id,
                Type = req.Status == TicketStatus.PendingConfirm ? TicketEventType.Resolution : TicketEventType.StatusChanged,
                AuthorId = me.UserId,
                Content = req.Note,
                FromStatus = from,
                ToStatus = req.Status,
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 员工确认解决 → 已关闭
        g.MapPost("/{id:long}/confirm", async (long id, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();
            if (t.ReporterId != me.UserId) return Results.Forbid();
            if (t.Status != TicketStatus.PendingConfirm) return Results.BadRequest(new { message = "当前状态不可确认" });

            t.Status = TicketStatus.Closed;
            t.ClosedAt = DateTimeOffset.UtcNow;
            t.UpdatedAt = DateTimeOffset.UtcNow;
            db.TicketEvents.Add(new TicketEvent
            {
                TicketId = t.Id, Type = TicketEventType.Confirmed, AuthorId = me.UserId,
                Content = "员工确认已解决", FromStatus = TicketStatus.PendingConfirm, ToStatus = TicketStatus.Closed,
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 重新打开（问题仍存在）
        g.MapPost("/{id:long}/reopen", async (long id, ReopenRequest req, ICurrentUser me, AppDbContext db, TicketService svc, CancellationToken ct) =>
        {
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (t is null) return Results.NotFound();
            if (!svc.CanView(me, t)) return Results.Forbid();
            if (t.Status is not (TicketStatus.PendingConfirm or TicketStatus.Closed))
                return Results.BadRequest(new { message = "当前状态不可重新打开" });

            var from = t.Status;
            t.Status = TicketStatus.InProgress;
            t.ClosedAt = null;
            t.UpdatedAt = DateTimeOffset.UtcNow;
            db.TicketEvents.Add(new TicketEvent
            {
                TicketId = t.Id, Type = TicketEventType.Reopened, AuthorId = me.UserId,
                Content = req.Reason ?? "重新打开", FromStatus = from, ToStatus = TicketStatus.InProgress,
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // 关联重复问题（处理人/管理员）
        g.MapPost("/{id:long}/link-duplicate", async (long id, LinkDuplicateRequest req, ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsHandler) return Results.Forbid();
            if (req.PrimaryTicketId == id) return Results.BadRequest(new { message = "不能关联到自身" });
            var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);
            var primary = await db.Tickets.FirstOrDefaultAsync(x => x.Id == req.PrimaryTicketId, ct);
            if (t is null || primary is null) return Results.NotFound();

            t.DuplicateOfId = primary.Id;
            t.UpdatedAt = DateTimeOffset.UtcNow;
            db.TicketEvents.Add(new TicketEvent
            {
                TicketId = t.Id, Type = TicketEventType.LinkedDuplicate, AuthorId = me.UserId,
                Content = $"关联到主工单 {primary.Code}",
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }

    private static Task<Ticket?> LoadFullAsync(AppDbContext db, long id, CancellationToken ct) =>
        db.Tickets
            .Include(t => t.Reporter).ThenInclude(u => u!.Department)
            .Include(t => t.Assignee).ThenInclude(u => u!.Department)
            .Include(t => t.Attachments)
            .Include(t => t.Events).ThenInclude(e => e.Author).ThenInclude(u => u!.Department)
            .Include(t => t.Events).ThenInclude(e => e.Attachments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    /// <summary>把预上传的附件关联到工单或某条事件（仅限本人上传且尚未关联）。</summary>
    private static async Task AttachAsync(
        AppDbContext db, List<long>? attachmentIds, long uploaderId, long ticketId, long? eventId, CancellationToken ct)
    {
        if (attachmentIds is null || attachmentIds.Count == 0) return;
        var atts = await db.Attachments
            .Where(a => attachmentIds.Contains(a.Id) && a.UploaderId == uploaderId
                        && a.TicketId == null && a.TicketEventId == null)
            .ToListAsync(ct);
        foreach (var a in atts)
        {
            a.TicketId = ticketId;
            a.TicketEventId = eventId;
        }
        if (atts.Count > 0) await db.SaveChangesAsync(ct);
    }
}
