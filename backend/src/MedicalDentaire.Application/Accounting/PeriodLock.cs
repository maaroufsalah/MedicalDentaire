using System.Globalization;
using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Accounting;
using MedicalDentaire.Domain.Deliveries;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Accounting;

public enum PeriodChangeKind { Added, Modified, Deleted }

/// <summary>One tracked change of an accounting document, as seen by the unit of work before it is saved.</summary>
public sealed record PeriodChange(object Entity, object? Original, PeriodChangeKind Kind, IReadOnlyCollection<string> ModifiedProperties);

/// <summary>
/// Period close rule (clôture de période), applied to every save by the unit of work so that no handler can forget it:
/// an accounting document (invoice, credit note, supplier invoice or credit note, payment, cash movement, COD remittance)
/// dated on or before the lock date can no longer be created, modified, validated or cancelled. Drafts carry no accounting
/// effect and stay free. Settling a closed document from an open period (payment, credit-note allocation) only moves its
/// paid/credited amounts and payment status, which stays allowed.
/// </summary>
public static class PeriodLock
{
    public const string ErrorCode = "PERIOD_CLOSED";

    /// <summary>Properties a later settlement may change on a document of a closed period.</summary>
    private static readonly HashSet<string> SettlementProperties = new(StringComparer.Ordinal)
    {
        nameof(Invoice.PaidAmount), nameof(Invoice.CreditedAmount), nameof(CreditNote.AllocatedAmount), nameof(CreditNote.RefundedAmount),
        nameof(Invoice.DgiStatus), nameof(Invoice.DgiReference), "UpdatedAt", "UpdatedBy", "Version",
    };

    /// <summary>Accounting date and "posted" flag of a guarded document; null for any other entity.</summary>
    public static (DateOnly Date, bool Posted, string Number, string Status)? Describe(object entity) => entity switch
    {
        Invoice i => (i.DocumentDate, i.Status != InvoiceStatus.Draft, i.Number, i.Status.ToString()),
        CreditNote c => (c.DocumentDate, c.Status != CreditNoteStatus.Draft, c.Number, c.Status.ToString()),
        SupplierInvoice s => (s.DocumentDate, s.Status != SupplierInvoiceStatus.Draft, s.Number, s.Status.ToString()),
        SupplierCreditNote s => (s.DocumentDate, s.Status != SupplierCreditNoteStatus.Draft, s.Number, s.Status.ToString()),
        Payment p => (p.PaymentDate, true, p.Number, p.Status.ToString()),
        CashMovement m => (DateOnly.FromDateTime(m.At), true, m.Reason ?? "", ""),
        CodRemittance r => (r.DocumentDate, r.Status != CodRemittanceStatus.Draft, r.Number, r.Status.ToString()),
        _ => null,
    };

    public static bool IsGuarded(object entity) => Describe(entity) is not null;

    /// <summary>Throws <see cref="ErrorCode"/> on the first change that touches a closed period.</summary>
    public static void Ensure(DateOnly? lockDate, IEnumerable<PeriodChange> changes)
    {
        if (lockDate is not { } locked) return;
        foreach (var change in changes)
        {
            var current = Describe(change.Entity);
            var original = change.Original is null ? null : Describe(change.Original);
            if (current is null) continue;
            var currentClosed = current.Value.Posted && current.Value.Date <= locked;
            var originalClosed = original is { Posted: true } o && o.Date <= locked;
            var violation = change.Kind switch
            {
                PeriodChangeKind.Added => currentClosed,
                PeriodChangeKind.Deleted => originalClosed || currentClosed,
                _ => (currentClosed || originalClosed) && !IsSettlement(change, original?.Status, current.Value.Status),
            };
            if (violation)
            {
                var date = (originalClosed ? original!.Value.Date : current.Value.Date).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                throw new DomainException(ErrorCode, $"The period is closed up to {locked:yyyy-MM-dd}: {current.Value.Number} ({date}) can no longer be created, changed, validated or cancelled.",
                    new Dictionary<string, object?>
                    {
                        ["lockDate"] = locked.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), ["number"] = current.Value.Number, ["date"] = date,
                    });
            }
        }
    }

    /// <summary>Only settlement amounts changed, and the status moved between "issued / partly paid / paid" (never to or from draft or cancelled).</summary>
    private static bool IsSettlement(PeriodChange change, string? originalStatus, string currentStatus)
    {
        foreach (var property in change.ModifiedProperties)
        {
            if (SettlementProperties.Contains(property)) continue;
            if (property == "Status" && originalStatus is not null && IsOpenStatus(originalStatus) && IsOpenStatus(currentStatus)) continue;
            return false;
        }

        return true;
    }

    private static bool IsOpenStatus(string status) => status is not ("Draft" or "Cancelled");
}

public sealed record PeriodClosureDto(Guid Id, PeriodAction Action, DateOnly? PreviousLockDate, DateOnly? LockDate, string? Reason, string? UserName, DateTime At);

public sealed record PeriodStatusDto(DateOnly? LockDate, IReadOnlyList<PeriodClosureDto> History);

public sealed record GetPeriodStatus : IQuery<PeriodStatusDto>;

/// <summary>Closes every day up to <paramref name="Through"/> (end of a month, or any date). The lock date only moves forward here.</summary>
public sealed record ClosePeriod(DateOnly Through, string? Reason) : ICommand<PeriodStatusDto>;

/// <summary>Reopens from <paramref name="From"/>: the new lock date becomes the day before (or nothing locked). Administrator only, reason required.</summary>
public sealed record ReopenPeriod(DateOnly From, string Reason) : ICommand<PeriodStatusDto>;

internal sealed class ClosePeriodValidator : AbstractValidator<ClosePeriod>
{
    public ClosePeriodValidator() => RuleFor(x => x.Reason).MaximumLength(500);
}

internal sealed class ReopenPeriodValidator : AbstractValidator<ReopenPeriod>
{
    public ReopenPeriodValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}

internal sealed class PeriodHandlers(IAppDbContext db, IAuditTrail audit, ICurrentUser user)
    : IQueryHandler<GetPeriodStatus, PeriodStatusDto>, ICommandHandler<ClosePeriod, PeriodStatusDto>, ICommandHandler<ReopenPeriod, PeriodStatusDto>
{
    public async Task<PeriodStatusDto> Handle(GetPeriodStatus q, CancellationToken ct)
    {
        var lockDate = await db.AccountingSettings.AsNoTracking().Select(s => s.LockDate).FirstOrDefaultAsync(ct);
        var history = await (from h in db.PeriodClosures.AsNoTracking()
                             join u in db.Users on h.UserId equals u.Id into us
                             from u in us.DefaultIfEmpty()
                             orderby h.At descending
                             select new PeriodClosureDto(h.Id, h.Action, h.PreviousLockDate, h.LockDate, h.Reason, u != null ? u.FullName : null, h.At)).Take(50).ToListAsync(ct);
        return new PeriodStatusDto(lockDate, history);
    }

    public async Task<PeriodStatusDto> Handle(ClosePeriod c, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (c.Through > today) throw new DomainException("PERIOD_IN_FUTURE", "A period can only be closed up to today.");
        var settings = await db.AccountingSettings.FirstOrDefaultAsync(ct) ?? db.AccountingSettings.Add(new AccountingSettings()).Entity;
        if (settings.LockDate is { } current && c.Through <= current)
        {
            throw new DomainException("PERIOD_ALREADY_CLOSED", "This date is already closed.", new Dictionary<string, object?> { ["lockDate"] = current.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) });
        }

        Record(settings, PeriodAction.Close, c.Through, c.Reason);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPeriodStatus(), ct);
    }

    public async Task<PeriodStatusDto> Handle(ReopenPeriod c, CancellationToken ct)
    {
        var settings = await db.AccountingSettings.FirstOrDefaultAsync(ct);
        if (settings?.LockDate is not { } current || c.From > current) throw new DomainException("PERIOD_NOT_CLOSED", "This date is not closed.");
        Record(settings, PeriodAction.Reopen, c.From.AddDays(-1), c.Reason.Trim());
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPeriodStatus(), ct);
    }

    private void Record(AccountingSettings settings, PeriodAction action, DateOnly? lockDate, string? reason)
    {
        var previous = settings.LockDate;
        settings.LockDate = lockDate;
        var closure = new PeriodClosure { Action = action, PreviousLockDate = previous, LockDate = lockDate, Reason = string.IsNullOrWhiteSpace(reason) ? null : reason, UserId = user.UserId, At = DateTime.UtcNow };
        db.PeriodClosures.Add(closure);
        audit.Record(action == PeriodAction.Close ? "PeriodClosed" : "PeriodReopened", nameof(PeriodClosure), closure.Id, new { From = previous, To = lockDate, Reason = reason });
    }
}
