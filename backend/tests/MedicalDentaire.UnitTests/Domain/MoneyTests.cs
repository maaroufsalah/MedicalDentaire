using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Settings;

namespace MedicalDentaire.UnitTests.Domain;

public sealed class MoneyTests
{
    [Fact]
    public void Line_amounts_apply_discount_then_vat_and_round_away_from_zero()
    {
        var line = Money.ComputeLine(quantity: 3, unitPriceHt: 10.005m, discountPercent: 10, taxRate: 20);

        line.TotalHt.Should().Be(27.01m);   // 30.015 * 0.9 = 27.0135
        line.TotalTax.Should().Be(5.40m);   // 27.01 * 0.2 = 5.402
        line.TotalTtc.Should().Be(32.41m);
    }

    [Fact]
    public void Invalid_discount_is_rejected()
    {
        var act = () => Money.ComputeLine(1, 10, 120, 20);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("INVALID_DISCOUNT");
    }

    [Fact]
    public void Document_sequence_formats_prefix_year_and_padding()
    {
        var sequence = new DocumentSequence { DocumentType = DocumentType.Invoice, Year = 2026, Prefix = "FA", Padding = 5, NextNumber = 42 };

        sequence.Take().Should().Be("FA-2026-00042");
        sequence.NextNumber.Should().Be(43);
    }

    [Fact]
    public void End_of_month_payment_term_lands_on_last_day()
    {
        var term = new PaymentTerm { Days = 30, EndOfMonth = true };
        term.DueDate(new DateOnly(2026, 1, 15)).Should().Be(new DateOnly(2026, 2, 28));
    }
}
