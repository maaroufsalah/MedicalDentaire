namespace MedicalDentaire.Domain.Catalog;

/// <summary>GTIN helpers (EAN-13, EAN-8, UPC-A): check digit computation and validation.</summary>
public static class Ean
{
    /// <summary>GS1 check digit: weights 3 and 1 alternating from the rightmost data digit.</summary>
    public static int CheckDigit(string digitsWithoutCheck)
    {
        var sum = 0;
        for (var i = 0; i < digitsWithoutCheck.Length; i++)
        {
            var digit = digitsWithoutCheck[digitsWithoutCheck.Length - 1 - i] - '0';
            sum += i % 2 == 0 ? digit * 3 : digit;
        }

        return (10 - (sum % 10)) % 10;
    }

    public static bool IsValidGtin(string code) =>
        code.Length is 8 or 12 or 13 or 14 && code.All(char.IsAsciiDigit) && CheckDigit(code[..^1]) == code[^1] - '0';

    /// <summary>
    /// Internal EAN-13: two-digit prefix from the GS1 "restricted circulation" range 20-29 (never
    /// clashes with a real manufacturer code), a 10-digit counter and the check digit.
    /// </summary>
    public static string Internal(string prefix, long counter)
    {
        if (prefix.Length != 2 || prefix[0] != '2' || !char.IsAsciiDigit(prefix[1]))
        {
            throw new DomainException("INVALID_BARCODE_PREFIX", "Internal barcode prefix must be between 20 and 29.");
        }

        var body = prefix + counter.ToString("D10", System.Globalization.CultureInfo.InvariantCulture);
        return body + CheckDigit(body);
    }

    public static BarcodeSymbology Detect(string code) => code.Length switch
    {
        13 when IsValidGtin(code) => BarcodeSymbology.Ean13,
        8 when IsValidGtin(code) => BarcodeSymbology.Ean8,
        12 when IsValidGtin(code) => BarcodeSymbology.UpcA,
        _ => BarcodeSymbology.Code128,
    };
}
