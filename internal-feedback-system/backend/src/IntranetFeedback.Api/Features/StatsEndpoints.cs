using IntranetFeedback.Api.Auth;
using IntranetFeedback.Api.Contracts;
using IntranetFeedback.Api.Infrastructure.Data;

namespace IntranetFeedback.Api.Features;

/// <summary>后台统计：问题数量、类型、处理时长、未解决工单及重复故障。</summary>
public static class StatsEndpoints
{
    public static void MapStatsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/stats").WithTags("Stats").RequireAuthorization();

        g.MapGet("/overview", async (ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            if (!me.IsHandler) return Results.Forbid();

            var total = await db.Tickets.CountAsync(ct);
            var open = await db.Tickets.CountAsync(t => t.Status != TicketStatus.Closed, ct);
            var unresolved = await db.Tickets.CountAsync(
                t => t.Status != TicketStatus.Closed && t.Status != TicketStatus.PendingConfirm, ct);
            var duplicateGroups = await db.Tickets
                .Where(t => t.DuplicateOfId != null)
                .Select(t => t.DuplicateOfId)
                .Distinct().CountAsync(ct);

            var byStatus = await db.Tickets.GroupBy(t => t.Status)
                .Select(x => new StatusCount(x.Key, x.Count())).ToListAsync(ct);
            var byType = await db.Tickets.GroupBy(t => t.Type)
                .Select(x => new TypeCount(x.Key, x.Count())).ToListAsync(ct);

            // 平均处理时长（小时）：已解决/已关闭的 ResolvedAt - CreatedAt
            var resolved = await db.Tickets
                .Where(t => t.ResolvedAt != null)
                .Select(t => new { t.CreatedAt, t.ResolvedAt })
                .ToListAsync(ct);
            var avgHours = resolved.Count == 0
                ? 0
                : resolved.Average(r => (r.ResolvedAt!.Value - r.CreatedAt).TotalHours);

            return Results.Ok(new StatsOverviewDto(
                total, open, unresolved, duplicateGroups, Math.Round(avgHours, 1), byStatus, byType));
        });
    }
}
