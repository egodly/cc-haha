namespace Intranet.Portal.Api.Auth;

public class JwtOptions
{
    public string Issuer { get; set; } = "intranet-portal";
    public string Audience { get; set; } = "intranet-portal";
    /// <summary>对称签名密钥，至少 32 字节。生产环境从密钥管理或环境变量注入。</summary>
    public string SigningKey { get; set; } = string.Empty;
    /// <summary>访问令牌有效期（分钟）。</summary>
    public int AccessTokenMinutes { get; set; } = 480;
}
