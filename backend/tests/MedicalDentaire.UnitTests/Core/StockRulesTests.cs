using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Stock;

namespace MedicalDentaire.UnitTests.Core;

public sealed class StockRulesTests
{
    // ---- CUMP on receipt ----

    [Fact]
    public void Cump_after_a_receipt_weighs_the_stock_and_the_received_cost()
    {
        // 100 gloves at 40.00 + 50 received at 46.00 → (4000 + 2300) / 150 = 42.00
        WeightedAverageCost.AfterReceipt(onHand: 100, averageCost: 40m, quantity: 50, unitCost: 46m).Should().Be(42m);
    }

    [Fact]
    public void Cump_is_kept_to_four_decimals_rounded_half_away_from_zero()
    {
        // (3 × 10 + 1 × 11) / 4 = 10.25; (3 × 1 + 4 × 2) / 7 = 1.571428… → 1.5714
        WeightedAverageCost.AfterReceipt(3, 10m, 1, 11m).Should().Be(10.25m);
        WeightedAverageCost.AfterReceipt(3, 1m, 4, 2m).Should().Be(1.5714m);
        WeightedAverageCost.RoundCost(0.00005m).Should().Be(0.0001m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void With_nothing_on_hand_the_receipt_cost_becomes_the_cump(decimal onHand)
    {
        WeightedAverageCost.AfterReceipt(onHand, 99m, 10, 12.5m).Should().Be(12.5m);
    }

    [Fact]
    public void A_free_receipt_lowers_the_cump_but_never_below_zero()
    {
        WeightedAverageCost.AfterReceipt(10, 20m, 10, 0m).Should().Be(10m);
    }

    // ---- CUMP revaluation after the receipt (supplier invoice at another price, discount credit note) ----

    [Fact]
    public void Units_still_in_stock_are_capped_by_the_receipt_the_lot_and_the_variant()
    {
        WeightedAverageCost.UnitsStillInStock(quantity: 100, receivedNetOfReturns: 100, shelf: 100, onHand: 150).Should().Be(100);
        WeightedAverageCost.UnitsStillInStock(100, 100, shelf: 30, onHand: 150).Should().Be(30, "only 30 of the lot are left");
        WeightedAverageCost.UnitsStillInStock(100, receivedNetOfReturns: 80, 100, 150).Should().Be(80, "20 went back to the supplier");
        WeightedAverageCost.UnitsStillInStock(100, 100, 100, onHand: 10).Should().Be(10);
        WeightedAverageCost.UnitsStillInStock(100, receivedNetOfReturns: -5, 100, 100).Should().Be(0);
    }

    [Fact]
    public void Invoice_dearer_than_the_receipt_raises_the_cump_for_what_is_left_and_books_the_rest_as_variance()
    {
        // Received 100 at 40.00, 60 sold, 40 left (on hand 40). Invoiced at 42.00: +2.00 × 100.
        var r = WeightedAverageCost.Revalue(onHand: 40, averageCost: 40m, quantity: 100, inStock: 40, unitDifference: 2m);
        r.Before.Should().Be(40m);
        r.After.Should().Be(42m);
        r.StockAdjustment.Should().Be(80m);
        r.Variance.Should().Be(120m, "the 60 units already sold cannot be revalued");
        (r.StockAdjustment + r.Variance).Should().Be(200m);
    }

    [Fact]
    public void Discount_credit_note_lowers_the_cump_pro_rata_of_the_stock()
    {
        // 150 on hand at 42.00, of which 50 from the credited receipt: −3.00 on 50 → (6300 − 150) / 150 = 41.00
        var r = WeightedAverageCost.Revalue(150, 42m, 50, 50, -3m);
        r.After.Should().Be(41m);
        r.StockAdjustment.Should().Be(-150m);
        r.Variance.Should().Be(0m);
    }

    [Fact]
    public void Revaluation_never_takes_the_cump_below_zero_and_the_rest_goes_to_the_variance()
    {
        var r = WeightedAverageCost.Revalue(10, 1m, 10, 10, -5m);
        r.After.Should().Be(0m);
        r.StockAdjustment.Should().Be(-10m);
        r.Variance.Should().Be(-40m);
    }

    [Fact]
    public void Nothing_in_stock_means_everything_is_a_variance()
    {
        var r = WeightedAverageCost.Revalue(0, 40m, 100, 0, 2m);
        r.After.Should().Be(40m);
        r.StockAdjustment.Should().Be(0m);
        r.Variance.Should().Be(200m);
    }

    [Fact]
    public void Cump_rounding_left_over_is_kept_in_the_variance_so_nothing_is_lost()
    {
        // 3 on hand at 10.00, +0.01 on 1 unit: CUMP 10.003333 → 10.0033, stock +0.01 (0.0099 rounded), variance 0.00
        var r = WeightedAverageCost.Revalue(3, 10m, 1, 1, 0.01m);
        r.After.Should().Be(10.0033m);
        (r.StockAdjustment + r.Variance).Should().Be(0.01m);
    }

    // ---- Stock levels: physical, reserved, available ----

    [Fact]
    public void Available_is_physical_minus_reserved()
    {
        var level = new StockLevel { OnHand = 50, Reserved = 20 };
        level.Available.Should().Be(30);
        level.CanIssue(30).Should().BeTrue();
        level.CanIssue(31).Should().BeFalse("reserved units belong to an order");
    }

    [Fact]
    public void Receipt_and_exit_move_the_physical_quantity()
    {
        var level = new StockLevel();
        level.Receive(10);
        level.Issue(4);
        level.OnHand.Should().Be(6);
    }

    [Fact]
    public void An_exit_beyond_the_free_stock_is_refused_and_changes_nothing()
    {
        var level = new StockLevel { OnHand = 10, Reserved = 8 };
        var act = () => level.Issue(3);
        act.Should().Throw<DomainException>().Where(e => e.Code == "INSUFFICIENT_STOCK");
        level.OnHand.Should().Be(10);
    }

    [Fact]
    public void Negative_quantities_are_refused_the_direction_comes_from_the_locations()
    {
        var level = new StockLevel { OnHand = 10 };
        level.Invoking(l => l.Issue(-1)).Should().Throw<DomainException>().Where(e => e.Code == "NEGATIVE_QUANTITY");
        level.Invoking(l => l.Receive(-1)).Should().Throw<DomainException>().Where(e => e.Code == "NEGATIVE_QUANTITY");
    }

    [Fact]
    public void Reservation_takes_only_free_stock_and_returns_what_it_got()
    {
        var level = new StockLevel { OnHand = 10, Reserved = 4 };
        level.Reserve(10).Should().Be(6, "only 6 are free");
        level.Reserved.Should().Be(10);
        level.Reserve(1).Should().Be(0);
        level.Reserve(-3).Should().Be(0);
        level.Reserved.Should().Be(10);
    }

    [Fact]
    public void Release_gives_back_reserved_units_never_below_zero()
    {
        var level = new StockLevel { OnHand = 10, Reserved = 5 };
        level.Release(2);
        level.Reserved.Should().Be(3);
        level.Release(99);
        level.Reserved.Should().Be(0);
        level.Release(-1);
        level.Reserved.Should().Be(0);
    }

    // ---- FEFO picking ----

    private sealed record Source(string Lot, decimal Free);

    [Fact]
    public void Fefo_takes_the_earliest_sources_first_and_splits_across_lots()
    {
        // REC-10 journey: 9 on GNT-2702 (earliest expiry), 30 on GNT-2709, 11 on GNT-2712, order of 50.
        var sources = new[] { new Source("GNT-2702", 9), new Source("GNT-2709", 30), new Source("GNT-2712", 20) };
        FefoPicker.Pick(sources, 50, s => s.Free).Select(p => (p.Source.Lot, p.Quantity))
            .Should().Equal(("GNT-2702", 9m), ("GNT-2709", 30m), ("GNT-2712", 11m));
    }

    [Fact]
    public void Fefo_skips_empty_sources_and_leaves_a_shortage_untaken()
    {
        var sources = new[] { new Source("A", 0), new Source("B", -2), new Source("C", 5) };
        var picked = FefoPicker.Pick(sources, 8, s => s.Free);
        picked.Should().ContainSingle().Which.Should().Be((sources[2], 5m));
    }

    [Fact]
    public void Fefo_takes_nothing_for_a_zero_quantity()
    {
        FefoPicker.Pick(new[] { new Source("A", 5) }, 0, s => s.Free).Should().BeEmpty();
    }

    // ---- Lots ----

    [Fact]
    public void A_lot_is_expired_the_day_after_its_expiry_date()
    {
        var lot = new Lot { ExpiryDate = new DateOnly(2027, 2, 28) };
        lot.IsExpired(new DateOnly(2027, 2, 28)).Should().BeFalse("it can still leave on its last day");
        lot.IsExpired(new DateOnly(2027, 3, 1)).Should().BeTrue();
        new Lot().IsExpired(new DateOnly(2099, 1, 1)).Should().BeFalse("no expiry date, never expired");
    }
}
