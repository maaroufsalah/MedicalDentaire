using FluentAssertions;
using MedicalDentaire.Domain.Accounting;

namespace MedicalDentaire.UnitTests.Domain;

public sealed class StampDutyTests
{
    private static AccountingSettings Settings(bool enabled = true, bool chargedToCustomer = true) =>
        new() { StampDutyEnabled = enabled, StampDutyRate = 0.25m, StampDutyRounding = StampDutyRounding.Cent, StampDutyChargedToCustomer = chargedToCustomer };

    [Fact]
    public void Cash_to_collect_adds_the_duty_only_when_the_customer_pays_it()
    {
        Settings().CashToCollect(4531.20m).Should().Be(4542.53m);
        Settings(chargedToCustomer: false).CashToCollect(4531.20m).Should().Be(4531.20m);
        Settings(enabled: false).CashToCollect(4531.20m).Should().Be(4531.20m);
    }

    [Fact]
    public void Cash_charged_to_the_customer_splits_into_the_invoice_part_and_the_duty()
    {
        Settings().SplitCash(4542.53m).Should().Be((4531.20m, 11.33m));
    }

    [Fact]
    public void A_rounding_centime_stays_in_the_amount_so_the_drawer_matches_the_cash()
    {
        // 401,99 + 1,00 = 402,99 but 402,00 + 1,01 = 403,01: from 403,00 the centime left by rounding is kept in the amount.
        var (amount, duty) = Settings().SplitCash(403.00m);
        duty.Should().Be(1.00m);
        amount.Should().Be(402.00m);
    }

    [Fact]
    public void Cash_borne_by_the_company_settles_in_full_and_the_duty_is_an_expense()
    {
        Settings(chargedToCustomer: false).SplitCash(4531.20m).Should().Be((4531.20m, 11.33m));
        Settings(enabled: false).SplitCash(4531.20m).Should().Be((4531.20m, 0m));
    }
}
