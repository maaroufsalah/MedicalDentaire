using System.Security.Cryptography;
using MedicalDentaire.Application.Mail;
using Microsoft.AspNetCore.DataProtection;

namespace MedicalDentaire.Infrastructure.Mail;

/// <summary>
/// Secrets stored in the database (SMTP password) encrypted with ASP.NET Core Data Protection. The key ring lives in
/// <c>DataProtection:KeysPath</c> (a mounted folder in production): losing it makes the stored passwords unreadable.
/// </summary>
internal sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("MedicalDentaire.Secrets.v1");

    public string Protect(string plain) => _protector.Protect(plain);

    public string? Unprotect(string protectedValue)
    {
        try
        {
            return _protector.Unprotect(protectedValue);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
