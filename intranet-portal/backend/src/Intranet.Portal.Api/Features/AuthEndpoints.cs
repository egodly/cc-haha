using Intranet.Portal.Api.Auth;
using Intranet.Portal.Api.Contracts;
using Intranet.Portal.Api.Infrastructure.Data;
using Intranet.Portal.Api.Infrastructure.Sessions;
using Intranet.Portal.Api.Services;

namespace Intranet.Portal.Api.Features;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth").WithTags("Auth");

        // ---- 扫码登录（电脑端 / 插件） ----
        g.MapPost("/qr", async (QrCreateRequest req, QrLoginService qr, CancellationToken ct) =>
        {
            var s = await qr.CreateAsync(req.Channel, req.DeviceInfo, ct);
            return Results.Ok(new QrCreateResponse(s.Token, s.CreatedAt.Add(QrLoginService.Ttl)));
        }).AllowAnonymous();

        g.MapGet("/qr/{token}", async (string token, QrLoginService qr, CancellationToken ct) =>
        {
            var s = await qr.GetAsync(token, ct);
            return Results.Ok(new QrStatusResponse(s?.Status ?? QrSessionStatus.Expired));
        }).AllowAnonymous();

        // 小程序端已登录，扫码后调用
        g.MapPost("/qr/{token}/scan", async (string token, QrLoginService qr, ICurrentUser me, CancellationToken ct) =>
            await qr.MarkScannedAsync(token, ct) ? Results.NoContent() : Results.BadRequest(new { message = "二维码已失效" }))
            .RequireAuthorization();

        // 小程序端确认登录
        g.MapPost("/qr/{token}/confirm", async (string token, QrLoginService qr, ICurrentUser me, CancellationToken ct) =>
            await qr.ConfirmAsync(token, me.UserId, ct) ? Results.NoContent() : Results.BadRequest(new { message = "二维码已失效" }))
            .RequireAuthorization();

        // 电脑端/插件轮询到 Confirmed 后换取访问令牌（一次性消费）
        g.MapPost("/qr/{token}/exchange", async (
            string token, QrLoginService qr, AppDbContext db,
            AuthSessionStore sessions, JwtTokenService jwt, CancellationToken ct) =>
        {
            var s = await qr.ConsumeConfirmedAsync(token, ct);
            if (s is null || s.UserId is null) return Results.BadRequest(new { message = "尚未确认或二维码已失效" });

            // 未认证请求，租户上下文为空，需忽略查询过滤器并按 Id 反查
            var user = await db.Users.IgnoreQueryFilters().Include(u => u.Department)
                .FirstOrDefaultAsync(u => u.Id == s.UserId && u.Status == UserStatus.Active, ct);
            if (user is null) return Results.BadRequest(new { message = "账号不可用" });

            var (token2, exp, _) = await IssueAsync(user, s.Channel, s.DeviceInfo, sessions, jwt, ct);
            return Results.Ok(new QrExchangeResponse(token2, exp, user.ToSummary()));
        }).AllowAnonymous();

        // ---- 小程序登录 / 绑定 ----
        g.MapPost("/wechat", async (
            WeChatLoginRequest req, AppDbContext db, AuthSessionStore sessions,
            JwtTokenService jwt, IConfiguration cfg, CancellationToken ct) =>
        {
            // 生产：用 req.Code 调用微信 jscode2session 换取 openId（TODO）。
            // 开发：允许直接传 openId（受 Auth:AllowDevWeChatOpenId 控制）。
            var openId = req.OpenId;
            if (string.IsNullOrEmpty(openId) || !cfg.GetValue("Auth:AllowDevWeChatOpenId", false))
                return Results.BadRequest(new { message = "缺少可用的微信登录凭证（生产环境请通过 code 换取 openId）" });

            // openId 全局唯一，反查其所属租户
            var user = await db.Users.IgnoreQueryFilters().Include(u => u.Department)
                .FirstOrDefaultAsync(u => u.WeChatOpenId == openId, ct);

            if (user is null || user.Status == UserStatus.Pending)
                return Results.Ok(new WeChatLoginResponse(true, null, null, user?.ToSummary()));
            if (user.Status == UserStatus.Disabled)
                return Results.StatusCode(403);

            var (t, exp, _) = await IssueAsync(user, EntryChannel.MiniProgram, "miniprogram", sessions, jwt, ct);
            return Results.Ok(new WeChatLoginResponse(false, t, exp, user.ToSummary()));
        }).AllowAnonymous();

        // 员工申请绑定身份（指定租户，待管理员审核）
        g.MapPost("/bind", async (BindRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Code == req.TenantCode && t.IsActive, ct);
            if (tenant is null) return Results.BadRequest(new { message = "租户不存在或已停用" });

            if (!string.IsNullOrEmpty(req.OpenId) &&
                await db.Users.IgnoreQueryFilters().AnyAsync(u => u.WeChatOpenId == req.OpenId, ct))
                return Results.Conflict(new { message = "该微信已绑定账号" });

            var user = new User
            {
                TenantId = tenant.Id,
                Name = req.Name,
                EmployeeNo = req.EmployeeNo,
                Email = req.Email,
                Phone = req.Phone,
                DepartmentId = req.DepartmentId,
                WeChatOpenId = req.OpenId,
                Role = UserRole.Employee,
                Status = UserStatus.Pending,
            };
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            await RbacSeeder.SyncLegacyRoleAsync(db, user, ct);
            await db.SaveChangesAsync(ct);
            return Results.Accepted($"/api/admin/users/{user.Id}", new { user.Id, message = "已提交，等待管理员审核" });
        }).AllowAnonymous();

        // ---- 账号密码登录（管理员/处理人员兜底，需指定租户） ----
        g.MapPost("/login", async (
            PasswordLoginRequest req, AppDbContext db, AuthSessionStore sessions,
            JwtTokenService jwt, CancellationToken ct) =>
        {
            var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Code == req.TenantCode && t.IsActive, ct);
            if (tenant is null) return Results.Unauthorized();

            var user = await db.Users.IgnoreQueryFilters().Include(u => u.Department).FirstOrDefaultAsync(
                u => u.TenantId == tenant.Id
                     && (u.EmployeeNo == req.Account || u.Email == req.Account)
                     && u.Status == UserStatus.Active, ct);
            if (user is null || string.IsNullOrEmpty(user.PasswordHash) ||
                !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
                return Results.Unauthorized();

            var (t, exp, _) = await IssueAsync(user, req.Channel, "password", sessions, jwt, ct);
            return Results.Ok(new TokenResponse(t, exp, user.ToSummary()));
        }).AllowAnonymous();

        // ---- 会话 ----
        g.MapPost("/logout", async (ICurrentUser me, AuthSessionStore sessions, CancellationToken ct) =>
        {
            if (me.SessionId is not null) await sessions.RevokeAsync(me.SessionId, ct);
            return Results.NoContent();
        }).RequireAuthorization();

        g.MapGet("/me", async (ICurrentUser me, AppDbContext db, CancellationToken ct) =>
        {
            var user = await db.Users.Include(u => u.Department).FirstOrDefaultAsync(u => u.Id == me.UserId, ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user.ToSummary());
        }).RequireAuthorization();
    }

    private static async Task<(string token, DateTimeOffset expiresAt, string sessionId)> IssueAsync(
        User user, EntryChannel channel, string? deviceInfo,
        AuthSessionStore sessions, JwtTokenService jwt, CancellationToken ct)
    {
        var session = await sessions.CreateAsync(user.Id, user.TenantId, channel, deviceInfo, ct);
        var (token, exp) = jwt.Issue(user, session.SessionId);
        return (token, exp, session.SessionId);
    }
}
