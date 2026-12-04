using CsCheck;
using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;

namespace MedicalDentaire.UnitTests.Properties;

/// <summary>
/// Property-based invariants of the core calculations (CsCheck: random inputs in realistic ranges, shrunk to the
/// smallest failing case on error). Amounts are generated in centimes, unit prices and costs with 4 decimals.
/// </summary>
public sealed class CoreInvariantTests
{
    private const int Iterations = 1000;
    private static readonly decimal[] VatRates = [0m, 7m, 10m, 14m, 20m];

    /// <summary>Amount in centimes between <paramref name="min"/> and <paramref name="max"/> dirhams.</summary>
    private static Gen<decimal> Amount(int min, int max) => Gen.Int[min * 100, max * 100].Select(c => c / 100m);

    private static readonly Gen<decimal> UnitPrice = Gen.Int[0, 50_000_0000].Select(p => p / 10_000m); // 0 to 50 000.0000
    private static readonly Gen<decimal> Quantity = Gen.Int[0, 10_000_000].Select(q => q / 1000m);      // 0 to 10 000.000
    private static readonly Gen<decimal> Discount = Gen.Int[0, 10_000].Select(d => d / 100m);           // 0 to 100.00 %
    private static readonly Gen<decimal> Vat = Gen.Int[0, VatRates.Length - 1].Select(i => VatRates[i]);
    private static readonly Gen<InvoiceLine> Line = Gen.Select(Quantity, UnitPrice, Discount, Vat,
        (q, p, d, t) => new InvoiceLine { Quantity = q, UnitPriceHt = p, DiscountPercent = d, TaxRate = t });

    private static bool IsCentimes(decimal value) => decimal.Round(value, 2) == value;

    // ---- Document totals ----

    [Fact]
    public void Document_total_is_the_sum_of_its_lines_to_the_centime()
    {
        Line.List[1, 30].Sample(lines =>
        {
            var invoice = new Invoice();
            invoice.Lines.AddRange(lines);
            invoice.Recalculate();

            foreach (var l in invoice.Lines)
            {
                IsCentimes(l.TotalHt).Should().BeTrue();
                IsCentimes(l.TotalTax).Should().BeTrue();
                l.TotalTtc.Should().Be(l.TotalHt + l.TotalTax);
                Math.Abs(l.TotalHt - (l.Quantity * l.UnitPriceHt * (1 - (l.DiscountPercent / 100m)))).Should().BeLessThanOrEqualTo(0.005m);
            }

            invoice.TotalHt.Should().Be(invoice.Lines.Sum(l => l.TotalHt));
            invoice.TotalTax.Should().Be(invoice.Lines.Sum(l => l.TotalTax));
            invoice.TotalTtc.Should().Be(invoice.TotalHt + invoice.TotalTax);

            var vat = DocumentTotals.VatByRate(invoice.Lines, l => l.TaxRate, l => l.TotalHt, l => l.TotalTax);
            vat.Sum(v => v.BaseHt).Should().Be(invoice.TotalHt);
            vat.Sum(v => v.Tax).Should().Be(invoice.TotalTax);
        }, iter: Iterations);
    }

    // ---- Allocation ≤ remaining due ----

    [Fact]
    public void Allocation_never_exceeds_what_is_due_nor_the_amount()
    {
        Gen.Select(Amount(0, 100_000), Amount(-100, 50_000).List[0, 15]).Sample((amount, balances) =>
        {
            var allocations = Allocation.Distribute(amount, balances.Select((b, i) => (Index: i, Balance: b)), d => d.Balance);

            allocations.All(a => a.Amount > 0 && a.Amount <= a.Document.Balance).Should().BeTrue();
            allocations.Select(a => a.Document.Index).Should().BeInAscendingOrder("oldest documents are settled first");
            allocations.Sum(a => a.Amount).Should().Be(Math.Min(amount, balances.Where(b => b > 0).Sum()));
        }, iter: Iterations);
    }

    // ---- Credit note ≤ invoiced ----

    [Fact]
    public void Credited_quantities_never_exceed_the_invoiced_quantity()
    {
        Gen.Select(Gen.Int[1, 1000], Gen.Int[0, 600].List[0, 10]).Sample((invoiced, requests) =>
        {
            var credited = 0m;
            foreach (var requested in requests)
            {
                if (CreditNoteRules.IsTooLarge(requested, invoiced, credited)) continue;
                credited += requested;
            }

            credited.Should().BeLessThanOrEqualTo(invoiced);
            CreditNoteRules.Creditable(invoiced, credited).Should().Be(invoiced - credited);
        }, iter: Iterations);
    }

    [Fact]
    public void A_credit_note_applies_to_its_invoice_at_most_what_is_owed_and_at_most_its_total()
    {
        Gen.Select(Amount(0, 50_000), Amount(-1_000, 50_000)).Sample((total, balance) =>
        {
            var applied = CreditNoteRules.AppliedToInvoice(total, balance);
            applied.Should().BeGreaterThanOrEqualTo(0).And.BeLessThanOrEqualTo(total);
            applied.Should().BeLessThanOrEqualTo(Math.Max(0, balance));
        }, iter: Iterations);
    }

    /// <summary>
    /// Issues one credit note per part on <paramref name="line"/>, each computed like the application does (D147):
    /// amounts capped by what the invoice line has left, the last part taking the exact remainder. Returns the total credited.
    /// </summary>
    private static decimal CreditInParts(InvoiceLine line, IEnumerable<decimal> parts)
    {
        var source = new CreditBase(line.Quantity, new LineAmounts(line.TotalHt, line.TotalTax, line.TotalTtc), 0, default);
        var total = 0m;
        foreach (var quantity in parts)
        {
            var note = new CreditNote();
            note.Lines.Add(new CreditNoteLine
            {
                InvoiceLineId = line.Id, Quantity = quantity, UnitPriceHt = line.UnitPriceHt, DiscountPercent = line.DiscountPercent, TaxRate = line.TaxRate,
            });
            note.Recalculate(new Dictionary<Guid, CreditBase> { [line.Id] = source });
            var l = note.Lines[0];
            source = source with
            {
                CreditedQuantity = source.CreditedQuantity + quantity,
                Credited = new LineAmounts(source.Credited.TotalHt + l.TotalHt, source.Credited.TotalTax + l.TotalTax, source.Credited.TotalTtc + l.TotalTtc),
            };
            total += note.TotalTtc;
        }

        return total;
    }

    [Fact]
    public void Three_separate_returns_of_one_invoice_line_credit_exactly_the_invoiced_amount()
    {
        // CORE-02. Invoice line: 3 × 0.05 HT, VAT 10 % → HT 0.15, VAT 0.015 → 0.02, TTC 0.17.
        var line = new InvoiceLine { Quantity = 3, UnitPriceHt = 0.05m, TaxRate = 10m };
        line.Recompute();
        line.TotalTtc.Should().Be(0.17m);

        // Each return of 1 alone would be 0.06 (0.05 + 0.01): 0.18 in all. The last one takes the remainder: 0.06 + 0.06 + 0.05.
        CreditInParts(line, [1, 1, 1]).Should().Be(0.17m);
    }

    [Fact]
    public void Partial_credit_notes_never_credit_more_than_the_invoice_line_amount()
    {
        Gen.Select(Line, Gen.Int[1, 10]).Sample((line, parts) =>
        {
            line.Quantity = Math.Max(parts, Math.Floor(line.Quantity));
            line.Recompute();
            var each = Math.Floor(line.Quantity / parts);
            var quantities = Enumerable.Range(0, parts).Select(i => i == parts - 1 ? line.Quantity - (each * (parts - 1)) : each).ToList();

            // Credited in full over several notes: exactly the line, never a centime more.
            CreditInParts(line, quantities).Should().Be(line.TotalTtc);

            // Stopped before the end: never more than the line either.
            CreditInParts(line, quantities.Take(parts - 1)).Should().BeLessThanOrEqualTo(line.TotalTtc);
        }, iter: Iterations);
    }

    // ---- Stock: never negative, reserved ≤ physical ----

    private enum StockOp { Receive, Issue, Reserve, Release }

    [Fact]
    public void Stock_never_goes_negative_and_reserved_never_exceeds_physical()
    {
        var op = Gen.Select(Gen.Int[0, 3].Select(i => (StockOp)i), Gen.Int[0, 5_000].Select(q => q / 10m));
        op.List[0, 60].Sample(ops =>
        {
            var level = new StockLevel();
            foreach (var (kind, quantity) in ops)
            {
                switch (kind)
                {
                    case StockOp.Receive: level.Receive(quantity); break;
                    case StockOp.Reserve: level.Reserve(quantity).Should().BeLessThanOrEqualTo(quantity); break;
                    case StockOp.Release: level.Release(quantity); break;
                    case StockOp.Issue:
                        var before = (level.OnHand, level.Reserved);
                        if (level.CanIssue(quantity)) level.Issue(quantity);
                        else
                        {
                            level.Invoking(l => l.Issue(quantity)).Should().Throw<DomainException>();
                            (level.OnHand, level.Reserved).Should().Be(before);
                        }

                        break;
                }

                level.OnHand.Should().BeGreaterThanOrEqualTo(0);
                level.Reserved.Should().BeGreaterThanOrEqualTo(0).And.BeLessThanOrEqualTo(level.OnHand);
                level.Available.Should().BeGreaterThanOrEqualTo(0);
            }
        }, iter: Iterations);
    }

    [Fact]
    public void Fefo_picking_never_takes_more_than_asked_nor_than_a_source_holds()
    {
        Gen.Select(Gen.Int[0, 2_000].Select(q => (decimal)q), Gen.Int[-10, 500].Select(q => (decimal)q).List[0, 12]).Sample((quantity, sources) =>
        {
            var picked = FefoPicker.Pick(sources.Select((s, i) => (Index: i, Free: s)), quantity, s => s.Free);
            picked.All(p => p.Quantity > 0 && p.Quantity <= p.Source.Free).Should().BeTrue();
            picked.Select(p => p.Source.Index).Should().BeInAscendingOrder();
            picked.Sum(p => p.Quantity).Should().Be(Math.Min(quantity, sources.Where(s => s > 0).Sum()));
        }, iter: Iterations);
    }

    // ---- CUMP ≥ 0 ----

    [Fact]
    public void Cump_after_a_receipt_is_never_negative_and_lies_between_the_old_cost_and_the_receipt_cost()
    {
        Gen.Select(Gen.Int[-100, 10_000].Select(q => (decimal)q), UnitPrice, Gen.Int[1, 10_000].Select(q => (decimal)q), UnitPrice)
            .Sample((onHand, average, quantity, cost) =>
            {
                var after = WeightedAverageCost.AfterReceipt(onHand, average, quantity, cost);
                after.Should().BeGreaterThanOrEqualTo(0);
                if (onHand > 0)
                {
                    after.Should().BeInRange(Math.Min(average, cost) - 0.00005m, Math.Max(average, cost) + 0.00005m);
                }
            }, iter: Iterations);
    }

    [Fact]
    public void Revaluation_keeps_the_cump_non_negative_and_loses_nothing()
    {
        var difference = Gen.Int[-500_0000, 500_0000].Select(d => d / 10_000m);
        Gen.Select(Gen.Int[0, 10_000].Select(q => (decimal)q), UnitPrice, Gen.Int[1, 10_000].Select(q => (decimal)q), difference)
            .Sample((onHand, average, quantity, unitDifference) =>
            {
                var inStock = WeightedAverageCost.UnitsStillInStock(quantity, quantity, onHand, onHand);
                var r = WeightedAverageCost.Revalue(onHand, average, quantity, inStock, unitDifference);
                r.After.Should().BeGreaterThanOrEqualTo(0);
                (r.StockAdjustment + r.Variance).Should().Be(Money.Round(quantity * unitDifference), "revaluation + variance = the whole difference");
                inStock.Should().BeLessThanOrEqualTo(Math.Min(quantity, onHand));
            }, iter: Iterations);
    }

    // ---- Cash: expected = float + movements ----

    [Fact]
    public void Expected_cash_is_the_float_plus_movements_and_payouts_never_overdraw_the_drawer()
    {
        Gen.Select(Amount(0, 5_000), Amount(-20_000, 20_000).List[0, 40]).Sample((openingFloat, requests) =>
        {
            var session = new CashSession { OpeningFloat = openingFloat };
            foreach (var amount in requests)
            {
                // A movement out is only recorded when the drawer holds it, like the handlers do.
                if (amount < 0 && !CashBalance.CanPayOut(session, -amount)) continue;
                session.Movements.Add(new CashMovement { Amount = amount });
                CashBalance.Expected(session).Should().BeGreaterThanOrEqualTo(0);
            }

            CashBalance.Expected(session).Should().Be(openingFloat + session.Movements.Sum(m => m.Amount));
            var counted = openingFloat;
            CashBalance.Difference(counted, CashBalance.Expected(session)).Should().Be(counted - CashBalance.Expected(session));
        }, iter: Iterations);
    }

    // ---- Price breaks ----

    [Fact]
    public void Resolved_price_is_the_base_price_or_the_highest_break_reached()
    {
        var breaks = Gen.Select(Gen.Int[1, 500].Select(q => (decimal)q), UnitPrice, (q, p) => new PriceBreak(q, p)).List[0, 6];
        Gen.Select(breaks, Quantity, UnitPrice).Sample((list, quantity, basePrice) =>
        {
            var price = PriceResolver.Resolve(list, quantity, basePrice);
            var reached = list.Where(b => b.MinQuantity <= Math.Max(quantity, 1)).ToList();
            if (reached.Count == 0) price.Should().Be(basePrice);
            else reached.Where(b => b.MinQuantity == reached.Max(x => x.MinQuantity)).Select(b => b.PriceHt).Should().Contain(price);
        }, iter: Iterations);
    }

    // ---- Numbering ----

    [Fact]
    public void Document_numbers_are_unique_and_consecutive()
    {
        Gen.Select(Gen.Int[0, Enum.GetValues<DocumentType>().Length - 1], Gen.Int[1, 1_000_000], Gen.Int[1, 200]).Sample((type, start, count) =>
        {
            var documentType = (DocumentType)type;
            var sequence = new DocumentSequence { DocumentType = documentType, Year = 2026, Prefix = DocumentSequence.DefaultPrefix(documentType), NextNumber = start };
            var numbers = Enumerable.Range(0, count).Select(_ => sequence.Take()).ToList();
            numbers.Should().OnlyHaveUniqueItems();
            sequence.NextNumber.Should().Be(start + count);
        }, iter: 200);
    }
}
