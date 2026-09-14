using IntranetFeedback.Api.Auth;
using IntranetFeedback.Api.Contracts;
using IntranetFeedback.Api.Infrastructure.Data;
using IntranetFeedback.Api.Infrastructure.Storage;
using IntranetFeedback.Api.Services;

namespace IntranetFeedback.Api.Features;

public static class AttachmentEndpoints
{
    // 允许的附件类型（图片/文档/日志），可按需扩展
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png", "image/jpeg", "image/gif", "image/webp",
        "application/pdf", "text/plain", "application/zip",
        "application/octet-stream",
    };
    private const long MaxSize = 20 * 1024 * 1024; // 20MB

    public static void MapAttachmentEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/attachments").WithTags("Attachments").RequireAuthorization();

        // 上传（先上传拿到 id，提交工单/事件时再关联）
        g.MapPost("", async (IFormFile file, ICurrentUser me, AppDbContext db, IFileStorage storage, CancellationToken ct) =>
        {
            if (file is null || file.Length == 0) return Results.BadRequest(new { message = "空文件" });
            if (file.Length > MaxSize) return Results.BadRequest(new { message = "文件过大（上限 20MB）" });
            if (!AllowedContentTypes.Contains(file.ContentType))
                return Results.BadRequest(new { message = $"不支持的文件类型：{file.ContentType}" });

            await using var stream = file.OpenReadStream();
            var key = await storage.SaveAsync(stream, file.FileName, ct);

            var att = new Attachment
            {
                FileName = Path.GetFileName(file.FileName),
                StorageKey = key,
                ContentType = file.ContentType,
                Size = file.Length,
                UploaderId = me.UserId,
            };
            db.Attachments.Add(att);
            await db.SaveChangesAsync(ct);
            return Results.Ok(att.ToDto());
        }).DisableAntiforgery();

        // 下载（鉴权访问）
        g.MapGet("/{id:long}", async (long id, ICurrentUser me, AppDbContext db, IFileStorage storage, TicketService svc, CancellationToken ct) =>
        {
            var att = await db.Attachments.Include(a => a.Ticket).FirstOrDefaultAsync(a => a.Id == id, ct);
            if (att is null) return Results.NotFound();

            // 未关联工单：仅上传者可见；已关联：需可查看该工单
            var allowed = att.UploaderId == me.UserId
                || (att.Ticket is not null && svc.CanView(me, att.Ticket));
            if (!allowed) return Results.Forbid();

            var stream = await storage.OpenReadAsync(att.StorageKey, ct);
            if (stream is null) return Results.NotFound();
            return Results.File(stream, att.ContentType, att.FileName, enableRangeProcessing: true);
        });
    }
}
