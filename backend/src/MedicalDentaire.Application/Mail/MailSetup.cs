using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Mail;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Mail;

public sealed record MailSettingsDto(
    bool Enabled, string? Host, int Port, SmtpSecurity Security, string? Username, bool HasPassword,
    string? SenderName, string? SenderAddress, string? ReplyTo, IReadOnlyList<int> DunningLevelDays);

public sealed record MailStatusDto(bool Enabled);

public sealed record MailTemplateDto(string Key, MailLanguage Language, string Subject, string Body, bool IsDefault, IReadOnlyList<string> Placeholders);

public sealed record MailTemplateInput(string Key, MailLanguage Language, string Subject, string Body);

public sealed record GetMailSettings : IQuery<MailSettingsDto>;

public sealed record GetMailStatus : IQuery<MailStatusDto>;

/// <summary>Password: null keeps the stored one, a value replaces it; <paramref name="ClearPassword"/> removes it.</summary>
public sealed record SaveMailSettings(
    bool Enabled, string? Host, int Port, SmtpSecurity Security, string? Username, string? Password, bool ClearPassword,
    string? SenderName, string? SenderAddress, string? ReplyTo, IReadOnlyList<int> DunningLevelDays) : ICommand<MailSettingsDto>;

public sealed record SendTestEmail(string To) : ICommand<Unit>;

public sealed record ListMailTemplates : IQuery<IReadOnlyList<MailTemplateDto>>;

public sealed record SaveMailTemplates(IReadOnlyList<MailTemplateInput> Items) : ICommand<IReadOnlyList<MailTemplateDto>>;

public sealed record ResetMailTemplate(string Key, MailLanguage Language) : ICommand<IReadOnlyList<MailTemplateDto>>;

internal sealed class SaveMailSettingsValidator : AbstractValidator<SaveMailSettings>
{
    public SaveMailSettingsValidator()
    {
        RuleFor(x => x.Host).MaximumLength(200).Matches("^[A-Za-z0-9.-]*$");
        RuleFor(x => x.Host).NotEmpty().When(x => x.Enabled);
        RuleFor(x => x.Port).InclusiveBetween(1, 65535);
        RuleFor(x => x.Security).IsInEnum();
        RuleFor(x => x.Username).MaximumLength(200);
        RuleFor(x => x.Password).MaximumLength(500);
        RuleFor(x => x.SenderName).MaximumLength(200);
        RuleFor(x => x.SenderAddress).NotEmpty().When(x => x.Enabled);
        RuleFor(x => x.SenderAddress).OptionalEmail().When(x => !string.IsNullOrWhiteSpace(x.SenderAddress));
        RuleFor(x => x.ReplyTo).OptionalEmail().When(x => !string.IsNullOrWhiteSpace(x.ReplyTo));
        RuleFor(x => x.DunningLevelDays).Must(d => d is { Count: >= 1 and <= 5 } && d.All(x => x is >= 0 and <= 3650) && d.Zip(d.Skip(1)).All(p => p.First < p.Second))
            .WithErrorCode(ValidationCodes.DunningLevels).WithMessage("Reminder levels are 1 to 5 increasing day counts (0 to 3650).");
    }
}

internal sealed class SendTestEmailValidator : AbstractValidator<SendTestEmail>
{
    public SendTestEmailValidator() => RuleFor(x => x.To).NotEmpty().EmailAddress().MaximumLength(254);
}

internal sealed class SaveMailTemplatesValidator : AbstractValidator<SaveMailTemplates>
{
    public SaveMailTemplatesValidator()
    {
        RuleFor(x => x.Items).NotNull();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.Key).NotEmpty().MaximumLength(40);
            i.RuleFor(x => x.Language).IsInEnum();
            i.RuleFor(x => x.Subject).NotEmpty().MaximumLength(300);
            i.RuleFor(x => x.Body).NotEmpty().MaximumLength(10000);
        });
    }
}

public static class MailSettingsLoader
{
    public static async Task<MailSettings> LoadAsync(IAppDbContext db, CancellationToken ct) =>
        await db.MailSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? new MailSettings();

    /// <summary>Enabled and complete: send buttons are usable.</summary>
    public static bool IsReady(MailSettings s) => s.Enabled && !string.IsNullOrWhiteSpace(s.Host) && !string.IsNullOrWhiteSpace(s.SenderAddress);

    /// <summary>Settings of a send action: refused with a translated code when sending is disabled or incomplete.</summary>
    public static async Task<MailSettings> RequireSendableAsync(IAppDbContext db, CancellationToken ct)
    {
        var s = await LoadAsync(db, ct);
        if (!s.Enabled) throw new DomainException(MailErrors.Disabled, "Sending e-mails is disabled (Paramètres → E-mail).");
        if (string.IsNullOrWhiteSpace(s.Host) || string.IsNullOrWhiteSpace(s.SenderAddress))
        {
            throw new DomainException(MailErrors.NotConfigured, "The SMTP server or the sender address is missing.");
        }

        return s;
    }

    public static SmtpConnection Connection(MailSettings s, ISecretProtector protector)
    {
        string? password = null;
        if (s.PasswordProtected is { Length: > 0 } stored)
        {
            password = protector.Unprotect(stored) ?? throw new DomainException(MailErrors.PasswordUnreadable, "The stored SMTP password cannot be decrypted; enter it again.");
        }

        return new SmtpConnection(s.Host!, s.Port, s.Security, string.IsNullOrWhiteSpace(s.Username) ? null : s.Username, password);
    }

    public static EmailMessage Message(MailSettings s, IReadOnlyList<string> to, IReadOnlyList<string> cc, string subject, string body, MailLanguage language,
        IReadOnlyList<EmailAttachment> attachments) =>
        new(string.IsNullOrWhiteSpace(s.SenderName) ? s.SenderAddress! : s.SenderName!, s.SenderAddress!, string.IsNullOrWhiteSpace(s.ReplyTo) ? null : s.ReplyTo,
            to, cc, subject, body, MailText.Html(body, language), attachments);
}

internal sealed class MailSetupHandlers(IAppDbContext db, IAuditTrail audit, ISecretProtector protector, IEmailSender sender, ITenantContext tenant)
    : IQueryHandler<GetMailSettings, MailSettingsDto>, IQueryHandler<GetMailStatus, MailStatusDto>, ICommandHandler<SaveMailSettings, MailSettingsDto>,
        ICommandHandler<SendTestEmail, Unit>, IQueryHandler<ListMailTemplates, IReadOnlyList<MailTemplateDto>>,
        ICommandHandler<SaveMailTemplates, IReadOnlyList<MailTemplateDto>>, ICommandHandler<ResetMailTemplate, IReadOnlyList<MailTemplateDto>>
{
    public async Task<MailSettingsDto> Handle(GetMailSettings q, CancellationToken ct) => ToDto(await MailSettingsLoader.LoadAsync(db, ct));

    public async Task<MailStatusDto> Handle(GetMailStatus q, CancellationToken ct)
    {
        return new MailStatusDto(MailSettingsLoader.IsReady(await MailSettingsLoader.LoadAsync(db, ct)));
    }

    public async Task<MailSettingsDto> Handle(SaveMailSettings c, CancellationToken ct)
    {
        var s = await db.MailSettings.FirstOrDefaultAsync(ct) ?? db.MailSettings.Add(new MailSettings()).Entity;
        s.Enabled = c.Enabled;
        s.Host = Clean(c.Host);
        s.Port = c.Port;
        s.Security = c.Security;
        s.Username = Clean(c.Username);
        s.SenderName = Clean(c.SenderName);
        s.SenderAddress = Clean(c.SenderAddress);
        s.ReplyTo = Clean(c.ReplyTo);
        s.DunningLevelDays = c.DunningLevelDays.ToList();
        var passwordChange = "kept";
        if (c.ClearPassword)
        {
            s.PasswordProtected = null;
            passwordChange = "cleared";
        }
        else if (!string.IsNullOrEmpty(c.Password))
        {
            s.PasswordProtected = protector.Protect(c.Password);
            passwordChange = "changed";
        }

        // Never the password itself, only whether it changed.
        audit.Record("MailSettingsUpdated", nameof(MailSettings), s.Id,
            new { c.Enabled, s.Host, c.Port, c.Security, s.Username, s.SenderAddress, s.ReplyTo, c.DunningLevelDays, Password = passwordChange });
        await db.SaveChangesAsync(ct);
        return ToDto(s);
    }

    /// <summary>
    /// Sent at once (not queued) so the administrator sees the SMTP answer. Allowed while sending is still disabled:
    /// it only checks the configuration, to the address typed in the dialog (D80).
    /// </summary>
    public async Task<Unit> Handle(SendTestEmail c, CancellationToken ct)
    {
        var s = await MailSettingsLoader.LoadAsync(db, ct);
        if (string.IsNullOrWhiteSpace(s.Host) || string.IsNullOrWhiteSpace(s.SenderAddress))
        {
            throw new DomainException(MailErrors.NotConfigured, "The SMTP server or the sender address is missing.");
        }

        // The tenant's own name, never the product's: the test e-mail goes out under the customer's identity.
        var profile = await db.CompanyProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var company = Showcase.TenantBranding.Of(profile, await db.Tenants.AsNoTracking().Where(t => t.Id == tenant.TenantId).Select(t => t.Name).FirstOrDefaultAsync(ct), Settings.BrandSlots.Empty).Name;
        var body = $"Bonjour,\n\nCe message confirme que l'envoi d'e-mails de {company} fonctionne.\n\nهذه رسالة تجريبية: إرسال البريد الإلكتروني يعمل بشكل صحيح.";
        var message = MailSettingsLoader.Message(s, [c.To.Trim()], [], $"Test d'envoi — {company}", body, MailLanguage.Fr, []);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            await sender.SendAsync(MailSettingsLoader.Connection(s, protector), message, timeout.Token);
        }
        catch (DomainException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            audit.Record("MailTestFailed", nameof(MailSettings), s.Id, new { c.To, Error = ex.Message });
            await db.SaveChangesAsync(ct);
            throw new DomainException(MailErrors.TestFailed, "The test e-mail could not be sent: " + ex.Message, new Dictionary<string, object?> { ["error"] = ex.Message });
        }

        audit.Record("MailTestSent", nameof(MailSettings), s.Id, new { c.To });
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public async Task<IReadOnlyList<MailTemplateDto>> Handle(ListMailTemplates q, CancellationToken ct)
    {
        var settings = await MailSettingsLoader.LoadAsync(db, ct);
        var stored = await db.MailTemplates.AsNoTracking().ToListAsync(ct);
        var list = new List<MailTemplateDto>();
        foreach (var key in MailTemplateCatalog.Keys(settings.DunningLevelDays.Count))
        {
            var placeholders = key.StartsWith(MailTemplateCatalog.DunningPrefix, StringComparison.Ordinal) ? MailTemplateCatalog.DunningPlaceholders : MailTemplateCatalog.DocumentPlaceholders;
            foreach (var language in Enum.GetValues<MailLanguage>())
            {
                var row = stored.FirstOrDefault(t => t.Key == key && t.Language == language);
                var (subject, body) = row is null ? MailTemplateCatalog.Default(key, language) : (row.Subject, row.Body);
                list.Add(new MailTemplateDto(key, language, subject, body, row is null, placeholders));
            }
        }

        return list;
    }

    public async Task<IReadOnlyList<MailTemplateDto>> Handle(SaveMailTemplates c, CancellationToken ct)
    {
        var known = MailTemplateCatalog.Keys(5).ToHashSet(StringComparer.Ordinal);
        if (c.Items.FirstOrDefault(i => !known.Contains(i.Key)) is { } unknown)
        {
            throw new DomainException("MAIL_TEMPLATE_UNKNOWN", $"Unknown template '{unknown.Key}'.", new Dictionary<string, object?> { ["key"] = unknown.Key });
        }

        var stored = await db.MailTemplates.ToListAsync(ct);
        foreach (var item in c.Items)
        {
            var row = stored.FirstOrDefault(t => t.Key == item.Key && t.Language == item.Language);
            var (subject, body) = MailTemplateCatalog.Default(item.Key, item.Language);
            var isDefault = item.Subject.Trim() == subject && item.Body.Trim() == body.Trim();
            if (isDefault)
            {
                if (row is not null) db.MailTemplates.Remove(row);
                continue;
            }

            if (row is null)
            {
                db.MailTemplates.Add(new MailTemplate { Key = item.Key, Language = item.Language, Subject = item.Subject.Trim(), Body = item.Body.Trim() });
            }
            else
            {
                row.Subject = item.Subject.Trim();
                row.Body = item.Body.Trim();
            }
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new ListMailTemplates(), ct);
    }

    public async Task<IReadOnlyList<MailTemplateDto>> Handle(ResetMailTemplate c, CancellationToken ct)
    {
        var row = await db.MailTemplates.FirstOrDefaultAsync(t => t.Key == c.Key && t.Language == c.Language, ct);
        if (row is not null)
        {
            db.MailTemplates.Remove(row);
            await db.SaveChangesAsync(ct);
        }

        return await Handle(new ListMailTemplates(), ct);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MailSettingsDto ToDto(MailSettings s) => new(
        s.Enabled, s.Host, s.Port, s.Security, s.Username, !string.IsNullOrEmpty(s.PasswordProtected), s.SenderName, s.SenderAddress, s.ReplyTo, s.DunningLevelDays);
}
