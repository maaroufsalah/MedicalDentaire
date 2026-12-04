using FluentAssertions;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Settings;

namespace MedicalDentaire.UnitTests.Core;

public sealed class PaymentRulesTests
{
    private sealed record Doc(string Number, decimal Balance);

    // ---- Allocation ----

    [Fact]
    public void A_payment_settles_the_oldest_documents_first_within_their_balance()
    {
        // REC-11: FA-1 still owes 119.00, FA-2 1 096.40: 1 215.40 in cash settles both exactly.
        var docs = new[] { new Doc("FA-1", 119m), new Doc("FA-2", 1096.40m) };
        Allocation.Distribute(1215.40m, docs, d => d.Balance).Select(x => (x.Document.Number, x.Amount))
            .Should().Equal(("FA-1", 119m), ("FA-2", 1096.40m));
    }

    [Fact]
    public void What_exceeds_the_open_balances_stays_unallocated()
    {
        var allocations = Allocation.Distribute(500m, new[] { new Doc("FA-1", 120m) }, d => d.Balance);
        allocations.Should().ContainSingle().Which.Amount.Should().Be(120m);
    }

    [Fact]
    public void A_partial_payment_stops_on_the_document_it_cannot_settle()
    {
        var docs = new[] { new Doc("FA-1", 100m), new Doc("FA-2", 100m), new Doc("FA-3", 100m) };
        Allocation.Distribute(150m, docs, d => d.Balance).Select(x => x.Amount).Should().Equal(100m, 50m);
    }

    [Fact]
    public void Documents_with_nothing_due_are_skipped_and_nothing_is_spread_from_zero()
    {
        var docs = new[] { new Doc("FA-0", 0m), new Doc("FA-1", -10m), new Doc("FA-2", 30m) };
        Allocation.Distribute(20m, docs, d => d.Balance).Should().ContainSingle().Which.Document.Number.Should().Be("FA-2");
        Allocation.Distribute(0m, docs, d => d.Balance).Should().BeEmpty();
    }

    [Fact]
    public void An_allocation_may_not_exceed_what_remains_due()
    {
        Allocation.Exceeds(119m, 119m).Should().BeFalse();
        Allocation.Exceeds(119.01m, 119m).Should().BeTrue();
    }

    [Fact]
    public void Unallocated_amount_and_cash_total_of_a_payment()
    {
        var payment = new Payment { Amount = 3000m, StampDuty = 7.50m, StampDutyChargedToCustomer = true };
        payment.Allocations.Add(new PaymentAllocation { Amount = 2000m });
        payment.Allocations.Add(new PaymentAllocation { Amount = 500m });
        payment.Unallocated.Should().Be(500m);
        payment.CashTotal.Should().Be(3007.50m, "the customer hands over the duty on top");

        payment.StampDutyChargedToCustomer = false;
        payment.CashTotal.Should().Be(3000m, "a duty borne by the company does not go through the drawer");
    }

    // ---- Cash sessions ----

    private static CashSession Session(decimal openingFloat, params decimal[] movements)
    {
        var session = new CashSession { OpeningFloat = openingFloat };
        foreach (var m in movements) session.Movements.Add(new CashMovement { Amount = m });
        return session;
    }

    [Fact]
    public void Expected_cash_is_the_float_plus_the_signed_movements()
    {
        // Float 500, sale 1 215.40, refund 110, cash out 200 → 1 405.40
        var session = Session(500m, 1215.40m, -110m, -200m);
        CashBalance.Expected(session).Should().Be(1405.40m);
        CashBalance.Expected(0m, []).Should().Be(0m);
    }

    [Fact]
    public void Closing_difference_is_counted_minus_expected()
    {
        CashBalance.Difference(counted: 1404.40m, expected: 1405.40m).Should().Be(-1m, "a shortfall is negative");
        CashBalance.Difference(1406m, 1405.40m).Should().Be(0.60m);
    }

    [Fact]
    public void Cash_cannot_leave_the_drawer_beyond_what_it_holds()
    {
        var session = Session(100m, 50m, -30m);
        CashBalance.CanPayOut(session, 120m).Should().BeTrue("exactly what is in the drawer");
        CashBalance.CanPayOut(session, 120.01m).Should().BeFalse();
    }

    // ---- Payment terms ----

    [Fact]
    public void Due_date_adds_the_term_days_and_end_of_month_moves_to_the_last_day()
    {
        new PaymentTerm { Days = 30 }.DueDate(new DateOnly(2026, 1, 31)).Should().Be(new DateOnly(2026, 3, 2));
        new PaymentTerm { Days = 30, EndOfMonth = true }.DueDate(new DateOnly(2026, 1, 31)).Should().Be(new DateOnly(2026, 3, 31));
        new PaymentTerm { Days = 0 }.DueDate(new DateOnly(2026, 12, 4)).Should().Be(new DateOnly(2026, 12, 4));
        new PaymentTerm { Days = 0, EndOfMonth = true }.DueDate(new DateOnly(2028, 2, 3)).Should().Be(new DateOnly(2028, 2, 29));
    }
}
