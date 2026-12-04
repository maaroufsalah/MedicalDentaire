using FluentValidation;
using MedicalDentaire.Application.Purchasing;

namespace MedicalDentaire.Application.Common;

/// <summary>
/// Stable codes of the business validation rules. The API returns them next to each field (with their
/// parameters) so the UI shows a translated message; the English text stays for logs and API clients.
/// Generic rules (required, max length, ranges…) get their code from the rule kind in the API layer.
/// </summary>
public static class ValidationCodes
{
    public const string IceFormat = "ICE_FORMAT";
    public const string PhoneFormat = "PHONE_FORMAT";
    public const string RibFormat = "RIB_FORMAT";
    public const string SkuFormat = "SKU_FORMAT";
    public const string SkuDuplicateInProduct = "SKU_DUPLICATE_IN_PRODUCT";
    public const string VariantRequired = "VARIANT_REQUIRED";
    public const string DueBeforeDocumentDate = "DUE_BEFORE_DOCUMENT_DATE";
    public const string ValidUntilBeforeDate = "VALID_UNTIL_BEFORE_DATE";
    public const string ExpectedBeforeDate = "EXPECTED_BEFORE_DATE";
    public const string PaymentPartnerExclusive = "PAYMENT_PARTNER_EXCLUSIVE";
    public const string PaymentReferenceRequired = "PAYMENT_REFERENCE_REQUIRED";
    public const string RefundMethod = "REFUND_METHOD";
    public const string AllocationsExceedAmount = "ALLOCATIONS_EXCEED_AMOUNT";
    public const string PermissionUnknown = "PERMISSION_UNKNOWN";
    public const string LabelsTooMany = "LABELS_TOO_MANY";
    public const string CashMovementTypeManual = "CASH_MOVEMENT_TYPE_MANUAL";
    public const string BarcodePrefixRange = "BARCODE_PREFIX_RANGE";
    public const string CategorySelfParent = "CATEGORY_SELF_PARENT";
    public const string LocationCodeDuplicate = "LOCATION_CODE_DUPLICATE";
    public const string DuplicateEntries = "DUPLICATE_ENTRIES";
    public const string LocaleUnsupported = "LOCALE_UNSUPPORTED";
    public const string TrackingUrlTemplate = "TRACKING_URL_TEMPLATE";
    public const string CarrierAdapterUnknown = "CARRIER_ADAPTER_UNKNOWN";
    public const string ShipmentModeTarget = "SHIPMENT_MODE_TARGET";
    public const string DeliveryProofRequired = "DELIVERY_PROOF_REQUIRED";
    public const string CollectMethod = "COLLECT_METHOD";
    public const string AgingBuckets = "AGING_BUCKETS";
    public const string AccountFormat = "ACCOUNT_FORMAT";
    public const string PeriodRange = "PERIOD_RANGE";
    public const string PosPaymentMethod = "POS_PAYMENT_METHOD";
    public const string PosQuickAmounts = "POS_QUICK_AMOUNTS";
    public const string DunningLevels = "DUNNING_LEVELS";
    public const string EmailList = "EMAIL_LIST";
}

internal static class ValidationRules
{
    /// <summary>Document notes (priced documents store 2000 characters).</summary>
    public const int DocumentNotes = 2000;

    /// <summary>Default text column size (EF convention for strings without an explicit length).</summary>
    public const int Text = 500;

    /// <summary>Moroccan ICE (Identifiant Commun de l'Entreprise): exactly 15 digits; empty is allowed.</summary>
    public static IRuleBuilderOptions<T, string?> Ice<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Matches(@"^(\d{15})?$").WithErrorCode(ValidationCodes.IceFormat).WithMessage("ICE must have 15 digits.");

    /// <summary>Digits with the usual separators and an optional leading +; empty is allowed.</summary>
    public static IRuleBuilderOptions<T, string?> Phone<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Matches(@"^(\+?[0-9][0-9 ().-]{5,24})?$").WithErrorCode(ValidationCodes.PhoneFormat).WithMessage("Invalid phone number.");

    /// <summary>Moroccan RIB: 24 digits (spaces tolerated); empty is allowed.</summary>
    public static IRuleBuilderOptions<T, string?> Rib<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(r => string.IsNullOrWhiteSpace(r) || r.Replace(" ", "", StringComparison.Ordinal) is { Length: 24 } d && d.All(char.IsAsciiDigit))
            .WithErrorCode(ValidationCodes.RibFormat).WithMessage("A RIB has 24 digits.");

    public static IRuleBuilderOptions<T, string?> OptionalEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.EmailAddress().MaximumLength(254);

    public static IRuleBuilderOptions<T, DateOnly?> NotBefore<T>(this IRuleBuilder<T, DateOnly?> rule, Func<T, DateOnly> date, string code, string message) =>
        rule.Must((x, d) => d is null || d.Value >= date(x)).WithErrorCode(code).WithMessage(message);

    public static IRuleBuilderOptions<T, string> Locale<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(l => l is "fr" or "ar" or "en").WithErrorCode(ValidationCodes.LocaleUnsupported).WithMessage("Language must be fr, ar or en.");
}

/// <summary>Rules shared by every priced document line (quotes, orders, invoices, purchase documents).</summary>
internal sealed class LineInputValidator : AbstractValidator<LineInput>
{
    public LineInputValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPriceHt).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.Description).MaximumLength(ValidationRules.Text);
    }
}
