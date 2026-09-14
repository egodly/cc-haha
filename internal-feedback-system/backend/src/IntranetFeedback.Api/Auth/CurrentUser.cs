using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace IntranetFeedback.Api.Auth;

/// <summary>当前请求的登录用户信息（从 JWT Claims 读取）。</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    long UserId { get; }
    UserRole Role { get; }
    string? SessionId { get; }
    bool IsAdmin { get; }
    bool IsHandler { get; }
}

public class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor) => _principal = accessor.HttpContext?.User;

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated ?? false;

    public long UserId
    {
        get
        {
            var raw = _principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                      ?? _principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(raw, out var id) ? id : 0;
        }
    }

    public UserRole Role
    {
        get
        {
            var raw = _principal?.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse<UserRole>(raw, out var r) ? r : UserRole.Employee;
        }
    }

    public string? SessionId => _principal?.FindFirstValue(JwtTokenService.SessionIdClaim);

    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsHandler => Role == UserRole.Handler || Role == UserRole.Admin;
}
