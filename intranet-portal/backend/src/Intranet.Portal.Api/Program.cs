using System.Text;
using Intranet.Portal.Api.Auth;
using Intranet.Portal.Api.Features;
using Intranet.Portal.Api.Infrastructure.Data;
using Intranet.Portal.Api.Infrastructure.Sessions;
using Intranet.Portal.Api.Infrastructure.Storage;
using Intranet.Portal.Api.Infrastructure.Tenancy;
using Intranet.Portal.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// ---------- 配置对象 ----------
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<LocalStorageOptions>(builder.Configuration.GetSection("Storage:Local"));

// ---------- 数据库：MySQL (Pomelo) ----------
var connString = builder.Configuration.GetConnectionString("MySql")
    ?? "Server=localhost;Port=3306;Database=intranet_portal;User=root;Password=root;";
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(connString, new MySqlServerVersion(new Version(8, 4, 0))));

// ---------- 临时状态：Redis（未配置则回退进程内） ----------
var redisConn = builder.Configuration.GetConnectionString("Redis")
    ?? builder.Configuration["Redis:ConnectionString"];
if (!string.IsNullOrWhiteSpace(redisConn))
{
    builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));
    builder.Services.AddSingleton<ITempStore, RedisTempStore>();
}
else
{
    builder.Services.AddSingleton<ITempStore, InMemoryTempStore>();
}

// ---------- 领域服务 ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<QrLoginService>();
builder.Services.AddScoped<AuthSessionStore>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<IPermissionService, PermissionService>();

// ---------- 鉴权 ----------
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.SigningKey))
    jwt.SigningKey = "dev-only-signing-key-please-override-in-production-32bytes!!";

// 确保 JwtTokenService(IOptions) 与下方校验用的是同一把密钥（含开发兜底）
builder.Services.PostConfigure<JwtOptions>(o =>
{
    if (string.IsNullOrWhiteSpace(o.SigningKey)) o.SigningKey = jwt.SigningKey;
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ClockSkew = TimeSpan.FromMinutes(1),
        };

        // 核对服务端会话是否仍存在，支持主动注销与到期退出；同时滑动续期。
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var sid = ctx.Principal?.FindFirst(JwtTokenService.SessionIdClaim)?.Value;
                if (string.IsNullOrEmpty(sid)) { ctx.Fail("缺少会话标识"); return; }
                var store = ctx.HttpContext.RequestServices.GetRequiredService<AuthSessionStore>();
                var session = await store.GetAsync(sid);
                if (session is null) { ctx.Fail("会话已失效"); return; }
                await store.TouchAsync(sid);
            }
        };
    });
builder.Services.AddAuthorization();

// ---------- OpenAPI & CORS ----------
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    // 客户端来源（小程序无同源限制；电脑端/插件开发期放开）。生产请收敛为白名单。
    var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
    if (origins is { Length: > 0 })
        p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    else
        p.SetIsOriginAllowed(_ => true).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
}));

var app = builder.Build();

app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // GET /openapi/v1.json
}

// 建表/改表始终跑（EF Core 迁移，幂等：已是最新结构时什么都不做）。
using (var migrateScope = app.Services.CreateScope())
{
    await migrateScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// 数据种子（默认租户/管理员/部门 + RBAC 目录、各租户系统角色、用户角色回填）：
// 开发环境自动跑；生产环境需要时用 Seed:RunOnStartup=true 显式开启（幂等，可反复执行）。
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Seed:RunOnStartup"))
{
    var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();
    await DbInitializer.InitializeAsync(app.Services, app.Configuration, loggerFactory.CreateLogger("DbInit"));

    using var rbacScope = app.Services.CreateScope();
    await RbacSeeder.RunAsync(rbacScope.ServiceProvider.GetRequiredService<AppDbContext>(),
        loggerFactory.CreateLogger("RbacSeed"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTimeOffset.UtcNow }))
    .WithTags("System");

app.MapAuthEndpoints();
app.MapPlatformEndpoints();
app.MapTicketEndpoints();
app.MapAttachmentEndpoints();
app.MapAdminEndpoints();
app.MapStatsEndpoints();
app.MapRbacEndpoints();

app.Run();
