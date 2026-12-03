using System.Globalization;
using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Accounting;
using MedicalDentaire.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Accounting;

/// <summary>
/// Accounts (CGNC) and journal codes used by the accounting export, by key. The defaults are the usual Moroccan
/// accounts; every one is editable in Paramètres → Comptabilité &amp; conformité and must be validated by the accountant.
/// VAT keys exist per rate of the tax-rate table ("vat.collected.20").
/// </summary>
public static class AccountCatalog
{
    public const string JournalSales = "journal.sales";
    public const string JournalPurchases = "journal.purchases";
    public const string JournalCash = "journal.cash";
    public const string JournalBank = "journal.bank";
    public const string JournalMisc = "journal.misc";
    public const string Customers = "customers";
    public const string Suppliers = "suppliers";
    public const string SalesGoods = "sales.goods";
    public const string SalesDeliveryFees = "sales.deliveryFees";
    public const string SalesCreditNotes = "sales.creditNotes";
    public const string PurchasesGoods = "purchases.goods";
    public const string PurchasesReturns = "purchases.returns";
    public const string PurchasesDiscounts = "purchases.discounts";
    public const string StockGoods = "stock.goods";
    public const string StockVariation = "stock.variation";
    public const string CarrierFees = "carrierFees";
    public const string RemittanceBank = "remittance.bank";
    public const string StampDutyState = "stampDuty.state";
    public const string StampDutyExpense = "stampDuty.expense";
    public const string CashExpense = "cash.expense";
    public const string CashTransfer = "cash.transfer";

    public static string VatCollected(decimal rate) => "vat.collected." + RateKey(rate);
    public static string VatDeductible(decimal rate) => "vat.deductible." + RateKey(rate);
    public static string Payment(PaymentMethod method) => "payment." + method;

    public static string RateKey(decimal rate) => rate.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Fixed keys and their default account, in display order.</summary>
    public static readonly IReadOnlyList<(string Key, string Group, string Default)> Fixed =
    [
        (JournalSales, "journals", "VTE"),
        (JournalPurchases, "journals", "ACH"),
        (JournalCash, "journals", "CAI"),
        (JournalBank, "journals", "BQ"),
        (JournalMisc, "journals", "OD"),
        (Customers, "partners", "3421"),
        (Suppliers, "partners", "4411"),
        (SalesGoods, "sales", "7111"),
        (SalesDeliveryFees, "sales", "7127"),
        (SalesCreditNotes, "sales", "7111"),
        (PurchasesGoods, "purchases", "6111"),
        (PurchasesReturns, "purchases", "6111"),
        (PurchasesDiscounts, "purchases", "6119"),
        (StockGoods, "purchases", "3111"),
        (StockVariation, "purchases", "6114"),
        (Payment(PaymentMethod.Cash), "treasury", "5161"),
        (Payment(PaymentMethod.Cheque), "treasury", "5141"),
        (Payment(PaymentMethod.Transfer), "treasury", "5141"),
        (Payment(PaymentMethod.Card), "treasury", "5141"),
        (Payment(PaymentMethod.CashOnDelivery), "treasury", "3488"),
        (RemittanceBank, "treasury", "5141"),
        (CarrierFees, "treasury", "6142"),
        (CashExpense, "treasury", "6125"),
        (CashTransfer, "treasury", "5115"),
        (StampDutyState, "stampDuty", "4458"),
        (StampDutyExpense, "stampDuty", "6167"),
    ];

    /// <summary>Every key with its default: fixed keys, then the collected/deductible VAT account of each rate.</summary>
    public static IReadOnlyList<(string Key, string Group, string Default, decimal? Rate)> All(IEnumerable<decimal> rates)
    {
        var list = Fixed.Select(f => (f.Key, f.Group, f.Default, (decimal?)null)).ToList();
        foreach (var rate in rates.Distinct().Order())
        {
            list.Add((VatCollected(rate), "vat", "4455", rate));
            list.Add((VatDeductible(rate), "vat", "34552", rate));
        }

        return list;
    }

    /// <summary>Resolved accounts of the tenant: stored values over the defaults (a key nobody saved yet keeps its default).</summary>
    public static async Task<IReadOnlyDictionary<string, string>> LoadAsync(IAppDbContext db, CancellationToken ct)
    {
        var rates = await db.TaxRates.AsNoTracking().IgnoreQueryFilters([QueryFilters.SoftDelete]).Select(t => t.Rate).ToListAsync(ct);
        var stored = await db.AccountMappings.AsNoTracking().ToDictionaryAsync(m => m.Key, m => m.Account, ct);
        var map = All(rates).ToDictionary(k => k.Key, k => k.Default);
        foreach (var (key, account) in stored) map[key] = account;
        return map;
    }

    public static string Get(IReadOnlyDictionary<string, string> map, string key) =>
        map.TryGetValue(key, out var account) ? account
        : key.StartsWith("vat.collected.", StringComparison.Ordinal) ? "4455"
        : key.StartsWith("vat.deductible.", StringComparison.Ordinal) ? "34552"
        : Fixed.First(f => f.Key == key).Default;
}

public static class AccountingSettingsLoader
{
    /// <summary>The tenant's settings, or the defaults when nothing was saved yet.</summary>
    public static async Task<AccountingSettings> LoadAsync(IAppDbContext db, CancellationToken ct) =>
        await db.AccountingSettings.AsNoTracking().FirstOrDefaultAsync(ct) ?? new AccountingSettings();
}

public sealed record AccountingSettingsDto(
    bool StampDutyEnabled, decimal StampDutyRate, StampDutyRounding StampDutyRounding, decimal? StampDutyMinimum, bool StampDutyChargedToCustomer,
    int DefaultPaymentDays, IReadOnlyList<int> AgingBuckets, decimal LateFineFirstMonthRate, decimal LateFineNextMonthRate,
    VatRegime VatRegime, bool DeductibleVatOnPayment, DateOnly? LockDate);

/// <summary>What the payment screen and the POS need to preview the duty (no other setting is exposed to cashiers).</summary>
public sealed record StampDutyRuleDto(bool Enabled, decimal Rate, StampDutyRounding Rounding, decimal? Minimum, bool ChargedToCustomer);

public sealed record AccountMappingDto(string Key, string Group, decimal? Rate, string Account, string DefaultAccount);

public sealed record AccountMappingInput(string Key, string Account);

public sealed record GetAccountingSettings : IQuery<AccountingSettingsDto>;

public sealed record SaveAccountingSettings(
    bool StampDutyEnabled, decimal StampDutyRate, StampDutyRounding StampDutyRounding, decimal? StampDutyMinimum, bool StampDutyChargedToCustomer,
    int DefaultPaymentDays, IReadOnlyList<int> AgingBuckets, decimal LateFineFirstMonthRate, decimal LateFineNextMonthRate,
    VatRegime VatRegime, bool DeductibleVatOnPayment) : ICommand<AccountingSettingsDto>;

public sealed record GetStampDutyRule : IQuery<StampDutyRuleDto>;

public sealed record ListAccountMappings : IQuery<IReadOnlyList<AccountMappingDto>>;

public sealed record SaveAccountMappings(IReadOnlyList<AccountMappingInput> Items) : ICommand<IReadOnlyList<AccountMappingDto>>;

internal sealed class SaveAccountingSettingsValidator : AbstractValidator<SaveAccountingSettings>
{
    public SaveAccountingSettingsValidator()
    {
        RuleFor(x => x.StampDutyRate).InclusiveBetween(0, 10);
        RuleFor(x => x.StampDutyRounding).IsInEnum();
        RuleFor(x => x.StampDutyMinimum).GreaterThanOrEqualTo(0).When(x => x.StampDutyMinimum is not null);
        RuleFor(x => x.DefaultPaymentDays).InclusiveBetween(0, 365);
        RuleFor(x => x.AgingBuckets).NotEmpty();
        RuleFor(x => x.AgingBuckets).Must(b => b is { Count: <= 8 } && b.All(d => d is > 0 and <= 3650) && b.Zip(b.Skip(1)).All(p => p.First < p.Second))
            .WithErrorCode(ValidationCodes.AgingBuckets).WithMessage("Buckets are increasing day counts (1 to 3650), 8 at most.");
        RuleFor(x => x.LateFineFirstMonthRate).InclusiveBetween(0, 100);
        RuleFor(x => x.LateFineNextMonthRate).InclusiveBetween(0, 100);
        RuleFor(x => x.VatRegime).IsInEnum();
    }
}

internal sealed class SaveAccountMappingsValidator : AbstractValidator<SaveAccountMappings>
{
    public SaveAccountMappingsValidator()
    {
        RuleFor(x => x.Items).NotNull();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.Key).NotEmpty().MaximumLength(60);
            i.RuleFor(x => x.Account).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9.]+$")
                .WithErrorCode(ValidationCodes.AccountFormat).WithMessage("An account or journal code has letters, digits or dots only.");
        });
    }
}

internal sealed class AccountingSettingsHandlers(IAppDbContext db, IAuditTrail audit)
    : IQueryHandler<GetAccountingSettings, AccountingSettingsDto>, ICommandHandler<SaveAccountingSettings, AccountingSettingsDto>,
        IQueryHandler<GetStampDutyRule, StampDutyRuleDto>, IQueryHandler<ListAccountMappings, IReadOnlyList<AccountMappingDto>>,
        ICommandHandler<SaveAccountMappings, IReadOnlyList<AccountMappingDto>>
{
    public async Task<AccountingSettingsDto> Handle(GetAccountingSettings q, CancellationToken ct) => ToDto(await AccountingSettingsLoader.LoadAsync(db, ct));

    public async Task<AccountingSettingsDto> Handle(SaveAccountingSettings c, CancellationToken ct)
    {
        var s = await db.AccountingSettings.FirstOrDefaultAsync(ct) ?? db.AccountingSettings.Add(new AccountingSettings()).Entity;
        s.StampDutyEnabled = c.StampDutyEnabled;
        s.StampDutyRate = c.StampDutyRate;
        s.StampDutyRounding = c.StampDutyRounding;
        s.StampDutyMinimum = c.StampDutyMinimum is > 0 ? c.StampDutyMinimum : null;
        s.StampDutyChargedToCustomer = c.StampDutyChargedToCustomer;
        s.DefaultPaymentDays = c.DefaultPaymentDays;
        s.AgingBuckets = c.AgingBuckets.ToList();
        s.LateFineFirstMonthRate = c.LateFineFirstMonthRate;
        s.LateFineNextMonthRate = c.LateFineNextMonthRate;
        s.VatRegime = c.VatRegime;
        s.DeductibleVatOnPayment = c.DeductibleVatOnPayment;
        audit.Record("AccountingSettingsUpdated", nameof(AccountingSettings), s.Id, c);
        await db.SaveChangesAsync(ct);
        return ToDto(s);
    }

    public async Task<StampDutyRuleDto> Handle(GetStampDutyRule q, CancellationToken ct)
    {
        var s = await AccountingSettingsLoader.LoadAsync(db, ct);
        return new StampDutyRuleDto(s.StampDutyEnabled, s.StampDutyRate, s.StampDutyRounding, s.StampDutyMinimum, s.StampDutyChargedToCustomer);
    }

    public async Task<IReadOnlyList<AccountMappingDto>> Handle(ListAccountMappings q, CancellationToken ct)
    {
        var rates = await db.TaxRates.AsNoTracking().Select(t => t.Rate).ToListAsync(ct);
        var stored = await db.AccountMappings.AsNoTracking().ToDictionaryAsync(m => m.Key, m => m.Account, ct);
        return AccountCatalog.All(rates).Select(k => new AccountMappingDto(k.Key, k.Group, k.Rate, stored.GetValueOrDefault(k.Key) ?? k.Default, k.Default)).ToList();
    }

    public async Task<IReadOnlyList<AccountMappingDto>> Handle(SaveAccountMappings c, CancellationToken ct)
    {
        var rates = await db.TaxRates.AsNoTracking().IgnoreQueryFilters([QueryFilters.SoftDelete]).Select(t => t.Rate).ToListAsync(ct);
        var known = AccountCatalog.All(rates).Select(k => k.Key).ToHashSet(StringComparer.Ordinal);
        var unknown = c.Items.FirstOrDefault(i => !known.Contains(i.Key));
        if (unknown is not null) throw new Domain.DomainException("ACCOUNT_KEY_UNKNOWN", $"Unknown account key '{unknown.Key}'.", new Dictionary<string, object?> { ["key"] = unknown.Key });

        var existing = await db.AccountMappings.ToDictionaryAsync(m => m.Key, ct);
        var changes = new List<object>();
        foreach (var item in c.Items)
        {
            var account = item.Account.Trim().ToUpperInvariant();
            if (existing.TryGetValue(item.Key, out var row))
            {
                if (row.Account == account) continue;
                changes.Add(new { item.Key, From = row.Account, To = account });
                row.Account = account;
            }
            else
            {
                db.AccountMappings.Add(new AccountMapping { Key = item.Key, Account = account });
                changes.Add(new { item.Key, To = account });
            }
        }

        if (changes.Count > 0) audit.Record("AccountMappingsUpdated", nameof(AccountMapping), null, changes);
        await db.SaveChangesAsync(ct);
        return await Handle(new ListAccountMappings(), ct);
    }

    internal static AccountingSettingsDto ToDto(AccountingSettings s) => new(
        s.StampDutyEnabled, s.StampDutyRate, s.StampDutyRounding, s.StampDutyMinimum, s.StampDutyChargedToCustomer,
        s.DefaultPaymentDays, s.AgingBuckets, s.LateFineFirstMonthRate, s.LateFineNextMonthRate, s.VatRegime, s.DeductibleVatOnPayment, s.LockDate);
}
