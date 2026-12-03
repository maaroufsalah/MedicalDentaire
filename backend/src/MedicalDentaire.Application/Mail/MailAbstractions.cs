using MedicalDentaire.Domain.Mail;

namespace MedicalDentaire.Application.Mail;

/// <summary>SMTP connection of a tenant, password already decrypted (never logged, never returned to a client).</summary>
public sealed record SmtpConnection(string Host, int Port, SmtpSecurity Security, string? Username, string? Password);

public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);

public sealed record EmailMessage(
    string FromName, string FromAddress, string? ReplyTo, IReadOnlyList<string> To, IReadOnlyList<string> Cc,
    string Subject, string TextBody, string HtmlBody, IReadOnlyList<EmailAttachment> Attachments);

/// <summary>Delivers one message through SMTP (MailKit in production, a fake in integration tests).</summary>
public interface IEmailSender
{
    Task SendAsync(SmtpConnection smtp, EmailMessage message, CancellationToken cancellationToken);
}

/// <summary>Encrypts secrets stored in the database (ASP.NET Core Data Protection, keys persisted outside the database).</summary>
public interface ISecretProtector
{
    string Protect(string plain);

    /// <summary>Null when the payload cannot be decrypted (keys lost or rotated away).</summary>
    string? Unprotect(string protectedValue);
}

/// <summary>Processes the outbound queue: called by the background worker.</summary>
public interface IOutboundEmailProcessor
{
    /// <summary>Sends the e-mails that are due; returns how many were processed.</summary>
    Task<int> ProcessDueAsync(CancellationToken cancellationToken);
}

public static class MailErrors
{
    /// <summary>Sending is disabled in Paramètres → E-mail.</summary>
    public const string Disabled = "MAIL_DISABLED";

    /// <summary>SMTP host or sender address missing.</summary>
    public const string NotConfigured = "MAIL_NOT_CONFIGURED";

    /// <summary>The stored password can no longer be decrypted (Data Protection keys lost): enter it again.</summary>
    public const string PasswordUnreadable = "MAIL_PASSWORD_UNREADABLE";

    /// <summary>The SMTP test failed (connection, authentication, refusal); the server message is in the parameters.</summary>
    public const string TestFailed = "MAIL_TEST_FAILED";

    /// <summary>No recipient, or an invalid address.</summary>
    public const string Recipients = "MAIL_RECIPIENTS";

    /// <summary>Nothing selected to remind, or an invoice that is not overdue anymore.</summary>
    public const string DunningNothing = "DUNNING_NOTHING_TO_SEND";
}
