using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Mail;

/// <summary>Transport security of the SMTP connection.</summary>
public enum SmtpSecurity { None, StartTls, Ssl }

/// <summary>Language of an e-mail and of the PDF attached to it.</summary>
public enum MailLanguage { Fr, Ar }

/// <summary>Documents that can be sent by e-mail (and keyed in the e-mail history).</summary>
public enum MailDocumentType { Quote, Invoice, CreditNote, CustomerStatement, PurchaseOrder }

/// <summary>Why an e-mail was sent: a document, a customer reminder (relance), the SMTP test or a public contact form message.</summary>
public enum MailPurpose { Document, Dunning, Test, ContactRequest }

public enum OutboundEmailStatus { Queued, Sent, Failed }

/// <summary>
/// SMTP settings of a tenant (one row, created on first save) and the customer dunning levels. Sending is disabled
/// until an administrator enables it. The password is stored encrypted (Data Protection) and never returned.
/// </summary>
public sealed class MailSettings : TenantEntity
{
    public bool Enabled { get; set; }
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;
    public string? Username { get; set; }

    /// <summary>Encrypted SMTP password (Data Protection payload); null when none.</summary>
    public string? PasswordProtected { get; set; }
    public string? SenderName { get; set; }
    public string? SenderAddress { get; set; }
    public string? ReplyTo { get; set; }

    /// <summary>Days past the due date from which each reminder level applies: level 1 = first value, and so on.</summary>
    public List<int> DunningLevelDays { get; set; } = [0, 15, 30];
    public uint Version { get; set; }
}

/// <summary>
/// A template edited by the tenant, overriding the built-in default of its key and language. Keys: one per document
/// type ("Invoice", "Quote"…) and one per reminder level ("Dunning.1", "Dunning.2"…).
/// </summary>
public sealed class MailTemplate : TenantEntity
{
    public string Key { get; set; } = "";
    public MailLanguage Language { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
}

/// <summary>
/// An e-mail waiting in the outbound queue or already processed by the background worker. Not part of the automatic
/// change trail (bodies and attachments would bloat it): sending is audited explicitly.
/// </summary>
public sealed class OutboundEmail : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public MailPurpose Purpose { get; set; }
    public Guid? PartnerId { get; set; }
    public MailLanguage Language { get; set; }

    /// <summary>Reminder level of a dunning e-mail.</summary>
    public int? DunningLevel { get; set; }

    /// <summary>Comma-separated addresses.</summary>
    public string To { get; set; } = "";
    public string? Cc { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public OutboundEmailStatus Status { get; set; } = OutboundEmailStatus.Queued;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTime NextAttemptAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? SentAt { get; set; }
    public List<OutboundEmailAttachment> Attachments { get; } = [];
    public List<OutboundEmailDocument> Documents { get; } = [];

    /// <summary>Attempts before the e-mail is marked failed.</summary>
    public const int MaxAttempts = 5;

    /// <summary>Records a failed attempt: retried later with a growing delay (1, 5, 15, 60 min), then failed for good.</summary>
    public void AttemptFailed(string error, DateTime now)
    {
        Attempts++;
        LastError = error.Length > 1000 ? error[..1000] : error;
        if (Attempts >= MaxAttempts)
        {
            Status = OutboundEmailStatus.Failed;
            return;
        }

        int[] delays = [1, 5, 15, 60];
        NextAttemptAt = now.AddMinutes(delays[Math.Min(Attempts - 1, delays.Length - 1)]);
    }

    /// <summary>Gives up at once (configuration error: sending disabled, no SMTP host…).</summary>
    public void Fail(string error)
    {
        Attempts++;
        LastError = error;
        Status = OutboundEmailStatus.Failed;
    }

    public void MarkSent(DateTime now)
    {
        Attempts++;
        Status = OutboundEmailStatus.Sent;
        SentAt = now;
        LastError = null;
        // The PDF is only needed until it is delivered; the history keeps the file name.
        foreach (var attachment in Attachments) attachment.Content = [];
    }
}

public sealed class OutboundEmailAttachment : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public Guid OutboundEmailId { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/pdf";
    public byte[] Content { get; set; } = [];
}

/// <summary>Document an e-mail is about: the history of a document lists the e-mails linked to it (a reminder links every invoice it lists).</summary>
public sealed class OutboundEmailDocument : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public Guid OutboundEmailId { get; set; }
    public MailDocumentType DocumentType { get; set; }
    public Guid DocumentId { get; set; }
}

/// <summary>
/// Customer reminder levels. Level n applies from <c>levelDays[n-1]</c> days past the due date. Reminders escalate one
/// level at a time: the next level (last sent + 1) is suggested once the invoice is that many days overdue and, when a
/// reminder was already sent, once the gap between the two levels has elapsed since it.
/// </summary>
public static class DunningRule
{
    public sealed record Suggestion(int? Level, DateOnly? NextDate);

    public static Suggestion Suggest(DateOnly dueDate, DateOnly today, IReadOnlyList<int> levelDays, int lastLevel, DateOnly? lastDate)
    {
        var next = lastLevel + 1;
        if (levelDays.Count == 0 || next > levelDays.Count) return new Suggestion(null, null);

        // Earliest day the next level is due: by the due date, and by the gap since the previous reminder.
        var byDue = dueDate.AddDays(Math.Max(levelDays[next - 1], 1));
        var date = byDue;
        if (lastLevel > 0 && lastDate is { } last)
        {
            var gap = Math.Max(levelDays[next - 1] - levelDays[lastLevel - 1], 1);
            var byGap = last.AddDays(gap);
            if (byGap > date) date = byGap;
        }

        return date <= today ? new Suggestion(next, date) : new Suggestion(null, date);
    }
}
