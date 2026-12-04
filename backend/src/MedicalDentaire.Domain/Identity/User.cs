using MedicalDentaire.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace MedicalDentaire.Domain.Identity;

/// <summary>Application user (ASP.NET Identity). Email is globally unique; a user belongs to exactly one tenant.</summary>
public sealed class User : IdentityUser<Guid>, ITenantOwned
{
    public User()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    public Guid TenantId { get; set; }
    public string FullName { get; set; } = "";
    public string PreferredLocale { get; set; } = "fr";
    public string PreferredTheme { get; set; } = "system";
    /// <summary>Colour palette id the user picked (Apparence). Null: the tenant's default palette.</summary>
    public string? PreferredPalette { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

public sealed class Role : IdentityRole<Guid>, ITenantOwned
{
    public Role()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid TenantId { get; set; }
    public string? Description { get; set; }

    /// <summary>System roles (Administrator) cannot be deleted nor stripped of permissions.</summary>
    public bool IsSystem { get; set; }

    public List<RolePermission> Permissions { get; } = [];
}

public sealed class RolePermission : ITenantOwned
{
    public Guid RoleId { get; set; }
    public string Permission { get; set; } = "";
    public Guid TenantId { get; set; }
}

/// <summary>
/// Opaque refresh token, stored only as a SHA-256 hash. Single use: refreshing deletes the row
/// atomically and issues a new one, so a stolen token works at most once.
/// </summary>
public sealed class RefreshToken : Entity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? UserAgent { get; set; }
    public string? Ip { get; set; }
}
