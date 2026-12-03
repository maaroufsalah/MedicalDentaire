using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MedicalDentaire.Application.Mail;

/// <summary>One document an e-mail is about, for the history.</summary>
public sealed record MailDocumentRef(MailDocumentType Type, Guid Id);

/// <summary>
/// Puts an e-mail in the outbound queue (same transaction as the caller's save). The worker sends it a few seconds
/// later, so a slow SMTP server never holds the request.
/// </summary>
public static class MailQueue
{
    public static OutboundEmail Enqueue(IAppDbContext db, ICurrentUser user, MailPurpose purpose, Guid? partnerId, MailLanguage language,
        IReadOnlyList<string> to, IReadOnlyList<string> cc, string subject, string body, IReadOnlyList<EmailAttachment> attachments,
        IReadOnlyList<MailDocumentRef> documents, int? dunningLevel = null)
    {
        var now = DateTime.UtcNow;
        var email = new OutboundEmail
        {
            Purpose = purpose, PartnerId = partnerId, Language = language, DunningLevel = dunningLevel,
            To = string.Join(", ", to), Cc = cc.Count == 0 ? null : string.Join(", ", cc),
            Subject = subject, Body = body, NextAttemptAt = now, CreatedAt = now, CreatedBy = user.UserId,
        };
        foreach (var a in attachments) email.Attachments.Add(new OutboundEmailAttachment { FileName = a.FileName, ContentType = a.ContentType, Content = a.Content });
        foreach (var d in documents.Distinct()) email.Documents.Add(new OutboundEmailDocument { DocumentType = d.Type, DocumentId = d.Id });
        db.OutboundEmails.Add(email);
        return email;
    }

    /// <summary>Trimmed, de-duplicated, valid recipients (at least one in To), else MAIL_RECIPIENTS.</summary>
    public static (IReadOnlyList<string> To, IReadOnlyList<string> Cc) Recipients(IEnumerable<string>? to, IEnumerable<string>? cc)
    {
        var toList = Clean(to);
        var ccList = Clean(cc).Where(a => !toList.Contains(a, StringComparer.OrdinalIgnoreCase)).ToList();
        var invalid = toList.Concat(ccList).FirstOrDefault(a => !MailText.IsValidAddress(a));
        if (toList.Count == 0 || invalid is not null || toList.Count + ccList.Count > 20)
        {
            throw new DomainException(MailErrors.Recipients, "At least one valid recipient is required (20 at most).", new Dictionary<string, object?> { ["address"] = invalid });
        }

        return (toList, ccList);
    }

    private static List<string> Clean(IEnumerable<string>? addresses) =>
        (addresses ?? []).SelectMany(MailText.Split).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}

internal sealed class OutboundEmailProcessor(IAppDbContext db, ITenantContext tenant, IEmailSender sender, ISecretProtector protector, ILogger<OutboundEmailProcessor> logger)
    : IOutboundEmailProcessor
{
    private const int BatchSize = 20;

    public async Task<int> ProcessDueAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        // Across tenants: each e-mail is then handled inside its own tenant.
        var due = await db.OutboundEmails.AsNoTracking().IgnoreQueryFilters([QueryFilters.Tenant])
            .Where(e => e.Status == OutboundEmailStatus.Queued && e.NextAttemptAt <= now)
            .OrderBy(e => e.NextAttemptAt).Take(BatchSize)
            .Select(e => new { e.Id, e.TenantId }).ToListAsync(cancellationToken);

        foreach (var item in due)
        {
            using var scope = tenant.Enter(item.TenantId);
            await ProcessOneAsync(item.Id, cancellationToken);
        }

        return due.Count;
    }

    private async Task ProcessOneAsync(Guid id, CancellationToken ct)
    {
        var email = await db.OutboundEmails.Include(e => e.Attachments).FirstOrDefaultAsync(e => e.Id == id && e.Status == OutboundEmailStatus.Queued, ct);
        if (email is null) return;

        var settings = await MailSettingsLoader.LoadAsync(db, ct);
        try
        {
            if (!settings.Enabled) throw new DomainException(MailErrors.Disabled, "Sending e-mails was disabled before this e-mail left.");
            if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.SenderAddress))
            {
                throw new DomainException(MailErrors.NotConfigured, "The SMTP server or the sender address is missing.");
            }

            var message = MailSettingsLoader.Message(settings, MailText.Split(email.To), MailText.Split(email.Cc), email.Subject, email.Body, email.Language,
                email.Attachments.Select(a => new EmailAttachment(a.FileName, a.ContentType, a.Content)).ToList());
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(60));
            await sender.SendAsync(MailSettingsLoader.Connection(settings, protector), message, timeout.Token);
            email.MarkSent(DateTime.UtcNow);
        }
        catch (DomainException ex)
        {
            // Configuration problem: retrying would not help.
            email.Fail(ex.Code);
            logger.LogWarning("Outbound e-mail {EmailId} failed: {Code}", email.Id, ex.Code);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            email.AttemptFailed(ex.Message, DateTime.UtcNow);
            logger.LogWarning(ex, "Outbound e-mail {EmailId} attempt {Attempt} failed", email.Id, email.Attempts);
        }

        await db.SaveChangesAsync(ct);
    }
}
