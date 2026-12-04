using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Settings;

namespace MedicalDentaire.UnitTests.Core;

public sealed class PurchasingRulesTests
{
    private static PurchaseOrder Order(PurchaseOrderStatus status, params (decimal Ordered, decimal Received)[] lines)
    {
        var po = new PurchaseOrder { Status = status };
        foreach (var (ordered, received) in lines)
        {
            po.Lines.Add(new PurchaseOrderLine { Quantity = ordered, ReceivedQuantity = received, UnitPriceHt = 10m, TaxRate = 20m });
        }

        return po;
    }

    // ---- Suppliers ----

    [Fact]
    public void A_new_supplier_is_active_gets_an_FR_code_and_its_payment_term_sets_the_due_date()
    {
        var sequence = new DocumentSequence { DocumentType = DocumentType.Supplier, Prefix = DocumentSequence.DefaultPrefix(DocumentType.Supplier), NextNumber = 7 };
        var supplier = new Supplier { Name = "Fournisseur Atlas Dentaire", Code = sequence.Take(), PaymentTerm = new PaymentTerm { Days = 60 } };

        supplier.IsActive.Should().BeTrue();
        supplier.Id.Should().NotBeEmpty("ids are generated in the application (UUID v7)");
        supplier.Code.Should().Be("FR00007");
        supplier.PaymentTerm.DueDate(new DateOnly(2026, 12, 4)).Should().Be(new DateOnly(2027, 2, 2));
    }

    // ---- Purchase order statuses ----

    [Theory]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Confirmed)]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Cancelled)]
    [InlineData(PurchaseOrderStatus.Confirmed, PurchaseOrderStatus.PartiallyReceived)]
    [InlineData(PurchaseOrderStatus.Confirmed, PurchaseOrderStatus.Received)]
    [InlineData(PurchaseOrderStatus.Confirmed, PurchaseOrderStatus.Cancelled)]
    [InlineData(PurchaseOrderStatus.Confirmed, PurchaseOrderStatus.Closed)]
    [InlineData(PurchaseOrderStatus.PartiallyReceived, PurchaseOrderStatus.Received)]
    [InlineData(PurchaseOrderStatus.PartiallyReceived, PurchaseOrderStatus.Closed)]
    [InlineData(PurchaseOrderStatus.Received, PurchaseOrderStatus.Closed)]
    public void Purchase_order_allowed_transitions(PurchaseOrderStatus from, PurchaseOrderStatus to)
    {
        var po = Order(from);
        po.MoveTo(to);
        po.Status.Should().Be(to);
    }

    [Theory]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Received)]
    [InlineData(PurchaseOrderStatus.PartiallyReceived, PurchaseOrderStatus.Cancelled)]
    [InlineData(PurchaseOrderStatus.Received, PurchaseOrderStatus.Confirmed)]
    [InlineData(PurchaseOrderStatus.Closed, PurchaseOrderStatus.Confirmed)]
    [InlineData(PurchaseOrderStatus.Cancelled, PurchaseOrderStatus.Draft)]
    public void Purchase_order_forbidden_transitions(PurchaseOrderStatus from, PurchaseOrderStatus to)
    {
        var po = Order(from);
        po.Invoking(p => p.MoveTo(to)).Should().Throw<DomainException>().Where(e => e.Code == "INVALID_STATUS_TRANSITION");
        po.Status.Should().Be(from);
    }

    [Fact]
    public void Moving_to_the_same_status_is_a_no_op()
    {
        var po = Order(PurchaseOrderStatus.Closed);
        po.Invoking(p => p.MoveTo(PurchaseOrderStatus.Closed)).Should().NotThrow();
    }

    [Fact]
    public void A_partial_receipt_leaves_a_backorder_and_the_order_partially_received()
    {
        var po = Order(PurchaseOrderStatus.Confirmed, (100, 60), (20, 0));
        po.RefreshReceiptStatus();
        po.Status.Should().Be(PurchaseOrderStatus.PartiallyReceived);
        po.Lines.Select(l => l.Remaining).Should().Equal(40, 20);
    }

    [Fact]
    public void The_order_is_received_once_every_line_is_complete_and_over_receipt_leaves_nothing_due()
    {
        var po = Order(PurchaseOrderStatus.PartiallyReceived, (100, 100), (20, 25));
        po.RefreshReceiptStatus();
        po.Status.Should().Be(PurchaseOrderStatus.Received);
        po.Lines[1].Remaining.Should().Be(0);
    }

    [Fact]
    public void Nothing_received_keeps_the_order_confirmed_and_drafts_or_closed_orders_are_untouched()
    {
        var confirmed = Order(PurchaseOrderStatus.Confirmed, (10, 0));
        confirmed.RefreshReceiptStatus();
        confirmed.Status.Should().Be(PurchaseOrderStatus.Confirmed);

        var closed = Order(PurchaseOrderStatus.Closed, (10, 10));
        closed.RefreshReceiptStatus();
        closed.Status.Should().Be(PurchaseOrderStatus.Closed);
    }

    [Fact]
    public void Purchase_order_totals_are_the_sum_of_rounded_lines()
    {
        var po = Order(PurchaseOrderStatus.Draft, (3, 0), (1, 0));
        po.Lines[0].DiscountPercent = 10m; // 3 × 10 × 0.9 = 27.00, VAT 5.40
        po.Recalculate();
        po.TotalHt.Should().Be(37m);
        po.TotalTax.Should().Be(7.40m);
        po.TotalTtc.Should().Be(44.40m);
        po.Lines[0].NetUnitPrice.Should().Be(9m, "the receipt cost is the net unit price");
    }

    // ---- Goods receipt: partial, discrepancies, lots ----

    private static GoodsReceiptLine Line(Guid? orderLine, decimal expected, decimal received, DiscrepancyType declared = DiscrepancyType.None, string? lot = null) =>
        new() { PurchaseOrderLineId = orderLine, ExpectedQuantity = expected, ReceivedQuantity = received, DiscrepancyType = declared, LotNumber = lot };

    [Fact]
    public void Accepted_quantity_excludes_rejected_units_never_below_zero()
    {
        new GoodsReceiptLine { ReceivedQuantity = 10, RejectedQuantity = 3 }.AcceptedQuantity.Should().Be(7);
        new GoodsReceiptLine { ReceivedQuantity = 2, RejectedQuantity = 3 }.AcceptedQuantity.Should().Be(0);
    }

    [Fact]
    public void A_receipt_without_order_is_flagged()
    {
        new GoodsReceipt().WithoutOrder.Should().BeTrue();
        new GoodsReceipt { PurchaseOrderId = Guid.NewGuid() }.WithoutOrder.Should().BeFalse();
    }

    [Fact]
    public void Under_delivery_is_not_a_discrepancy_the_rest_stays_due()
    {
        var lines = new List<GoodsReceiptLine> { Line(Guid.NewGuid(), 100, 30) };
        ReceiptRules.ClassifyDiscrepancies(lines);
        lines[0].DiscrepancyType.Should().Be(DiscrepancyType.None);
    }

    [Fact]
    public void Two_lots_of_one_order_line_share_its_expectation()
    {
        // REC-02 / REC-04: 100 gloves ordered, 30 of lot GNT-2702 and 32 of GNT-2709 → 62 received, no discrepancy, 38 still due.
        var orderLine = Guid.NewGuid();
        var first = Line(orderLine, 100, 30, lot: "GNT-2702");
        var second = Line(orderLine, 0, 32, lot: "GNT-2709");
        var lines = new List<GoodsReceiptLine> { first, second };

        ReceiptRules.ExpectedOnOrderLine(lines, orderLine).Should().Be(100);
        ReceiptRules.ExpectedFor(lines, first).Should().Be(68, "the other lot already brought 32");
        ReceiptRules.ExpectedFor(lines, second).Should().Be(70, "REC-02: reste à recevoir 70");
        ReceiptRules.ClassifyDiscrepancies(lines);
        lines.Should().OnlyContain(l => l.DiscrepancyType == DiscrepancyType.None);
    }

    [Fact]
    public void Receiving_more_than_the_order_line_expects_is_an_excess_on_its_lines()
    {
        var orderLine = Guid.NewGuid();
        var lines = new List<GoodsReceiptLine> { Line(orderLine, 10, 8), Line(orderLine, 0, 5), Line(orderLine, 0, 0) };
        ReceiptRules.ClassifyDiscrepancies(lines);
        lines.Select(l => l.DiscrepancyType).Should().Equal(DiscrepancyType.Excess, DiscrepancyType.Excess, DiscrepancyType.None);
    }

    [Fact]
    public void A_product_not_ordered_is_an_excess_and_declared_discrepancies_are_kept()
    {
        var lines = new List<GoodsReceiptLine>
        {
            Line(null, 0, 4),
            Line(Guid.NewGuid(), 10, 2, DiscrepancyType.Missing),
            Line(Guid.NewGuid(), 10, 20, DiscrepancyType.Damaged),
            Line(Guid.NewGuid(), 10, 10, DiscrepancyType.NonCompliant),
            Line(Guid.NewGuid(), 10, 10, DiscrepancyType.Excess),
        };
        ReceiptRules.ClassifyDiscrepancies(lines);
        lines.Select(l => l.DiscrepancyType).Should().Equal(
            DiscrepancyType.Excess, DiscrepancyType.Missing, DiscrepancyType.Damaged, DiscrepancyType.NonCompliant, DiscrepancyType.None);
    }

    [Fact]
    public void Expected_of_a_line_without_order_is_its_own_and_never_negative_on_an_order_line()
    {
        var free = Line(null, 5, 3);
        ReceiptRules.ExpectedFor([free], free).Should().Be(5);

        var orderLine = Guid.NewGuid();
        var a = Line(orderLine, 10, 4);
        var b = Line(orderLine, 0, 15);
        ReceiptRules.ExpectedFor([a, b], a).Should().Be(0);
    }

    // ---- Supplier invoice and credit note ----

    private static SupplierInvoice Invoice(decimal ttc, SupplierInvoiceStatus status = SupplierInvoiceStatus.Validated) =>
        new() { Status = status, TotalTtc = ttc };

    [Fact]
    public void Supplier_invoice_status_follows_payments_and_credits()
    {
        var invoice = Invoice(1000m);
        invoice.ApplyPayment(400m);
        invoice.Status.Should().Be(SupplierInvoiceStatus.PartiallyPaid);
        invoice.Balance.Should().Be(600m);

        invoice.ApplyCredit(600m);
        invoice.Status.Should().Be(SupplierInvoiceStatus.Paid);
        invoice.Balance.Should().Be(0m);
    }

    [Fact]
    public void A_credit_alone_makes_the_supplier_invoice_partially_paid()
    {
        var invoice = Invoice(10_285m + 1_000m);
        invoice.ApplyCredit(1_000m);
        invoice.Status.Should().Be(SupplierInvoiceStatus.PartiallyPaid);
        invoice.Balance.Should().Be(10_285m);
    }

    [Theory]
    [InlineData(SupplierInvoiceStatus.Draft)]
    [InlineData(SupplierInvoiceStatus.Cancelled)]
    public void Draft_or_cancelled_supplier_invoices_keep_their_status(SupplierInvoiceStatus status)
    {
        var invoice = Invoice(100m, status);
        invoice.ApplyPayment(100m);
        invoice.Status.Should().Be(status);
    }

    [Fact]
    public void Supplier_credit_note_available_amount_is_what_is_not_allocated()
    {
        var credit = new SupplierCreditNote { TotalTtc = 240m, AllocatedAmount = 100m };
        credit.Available.Should().Be(140m);
    }

    [Fact]
    public void Supplier_invoice_totals_follow_its_lines()
    {
        var invoice = new SupplierInvoice();
        invoice.Lines.Add(new SupplierInvoiceLine { Quantity = 100, UnitPriceHt = 42m, TaxRate = 20m });
        invoice.Lines.Add(new SupplierInvoiceLine { Quantity = 18, UnitPriceHt = 35m, TaxRate = 7m });
        invoice.Recalculate();
        invoice.TotalHt.Should().Be(4830m);
        invoice.TotalTax.Should().Be(840m + 44.10m);
        invoice.TotalTtc.Should().Be(4830m + 884.10m);
    }
}
