using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Intranet.Portal.Api.Infrastructure.Tenancy;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Intranet.Portal.Api.Auth;

public class JwtTokenService
{
    private readonly JwtOptions _opt;
    public JwtTokenService(IOptions<JwtOptions> opt) => _opt = opt.Value;

    public const string SessionIdClaim = "sid";
    public const string PlatformAdminClaim = "pa";

    public (string token, DateTimeOffset expiresAt) Issue(User user, string sessionId)
    {
        var expires = DateTimeOffset.UtcNow.AddMinutes(_opt.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(TenantContext.TenantIdClaim, user.TenantId.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(PlatformAdminClaim, user.IsPlatformAdmin ? "1" : "0"),
            new Claim(SessionIdClaim, sessionId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
}
