using Intranet.Portal.Api.Infrastructure.Data;

namespace Intranet.Portal.Api.Services;

/// <summary>
/// 权限判定：查当前用户名下所有角色的权限并集。经由 EF 的 Role 查询过滤器自动限定在当前租户内。
/// </summary>
public interface IPermissionService
{
    Task<bool> HasAsync(long userId, string permissionCode, CancellationToken ct = default);
    Task<HashSet<string>> GetAllAsync(long userId, CancellationToken ct = default);
}

public class PermissionService(AppDbContext db) : IPermissionService
{
    public Task<HashSet<string>> GetAllAsync(long userId, CancellationToken ct = default)
        => QueryCodes(userId).Distinct().ToHashSetAsync(ct);

    public Task<bool> HasAsync(long userId, string permissionCode, CancellationToken ct = default)
        => QueryCodes(userId).AnyAsync(code => code == permissionCode, ct);

    private IQueryable<string> QueryCodes(long userId) =>
        db.UserRoleAssignments
            .Where(a => a.UserId == userId)
            .SelectMany(a => a.Role!.Permissions)
            .Select(rp => rp.PermissionCode);
}
