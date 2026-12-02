using System.Security.Cryptography;
using System.Text;
using MedicalDentaire.Infrastructure.Tenancy;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MedicalDentaire.Infrastructure.Identity;

public sealed record AccessTokenClaims(Guid UserId, Guid TenantId, string Email, string FullName, IReadOnlyCollection<string> Permissions);

public sealed record IssuedTokens(string AccessToken, string RefreshToken, DateTime AccessExpiresAt, DateTime RefreshExpiresAt);

/// <summary>
/// HS256 access tokens (short-lived, carry permissions so authorization needs no DB hit) and
/// opaque refresh tokens (random bytes; only their SHA-256 hash is stored).
/// </summary>
public sealed class JwtTokenService(IConfiguration configuration)
{
    public const string Issuer = "medicaldentaire";
    public const string Audience = "medicaldentaire";
    public const int MinimumSecretBytes = 32;

    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    public TimeSpan AccessLifetime => TimeSpan.FromMinutes(configuration.GetValue("Jwt:AccessMinutes", 15));
    public TimeSpan RefreshLifetime => TimeSpan.FromDays(configuration.GetValue("Jwt:RefreshDays", 14));

    public IssuedTokens Issue(AccessTokenClaims claims, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(claims);
        var payload = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [ClaimNames.Subject] = claims.UserId.ToString(),
            [ClaimNames.Tenant] = claims.TenantId.ToString(),
            [ClaimNames.Email] = claims.Email,
            [ClaimNames.Name] = claims.FullName,
            [ClaimNames.Permission] = claims.Permissions.ToArray(),
            ["jti"] = Guid.NewGuid().ToString("N"),
        };
        var accessExpires = now.Add(AccessLifetime);
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Claims = payload,
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = accessExpires,
            SigningCredentials = new SigningCredentials(SigningKey(configuration), SecurityAlgorithms.HmacSha256),
        });

        var refresh = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));
        return new IssuedTokens(token, refresh, accessExpires, now.Add(RefreshLifetime));
    }

    public static string Hash(string refreshToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    public static SymmetricSecurityKey SigningKey(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrEmpty(secret) || Encoding.UTF8.GetByteCount(secret) < MinimumSecretBytes)
        {
            throw new InvalidOperationException($"Jwt:Secret must be configured with at least {MinimumSecretBytes} bytes.");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }
}
