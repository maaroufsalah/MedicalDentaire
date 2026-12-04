using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Sales;

namespace MedicalDentaire.UnitTests.Core;

public sealed class SalesRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);

    // ---- Quote ----

    [Theory]
    [InlineData(QuoteStatus.Draft, QuoteStatus.Sent)]
    [InlineData(QuoteStatus.Draft, QuoteStatus.Accepted)]
    [InlineData(QuoteStatus.Draft, QuoteStatus.Rejected)]
    [InlineData(QuoteStatus.Sent, QuoteStatus.Accepted)]
    [InlineData(QuoteStatus.Sent, QuoteStatus.Rejected)]
    [InlineData(QuoteStatus.Sent, QuoteStatus.Expired)]
    [InlineData(QuoteStatus.Sent, QuoteStatus.Draft)]
    [InlineData(QuoteStatus.Accepted, QuoteStatus.Converted)]
    public void Quote_allowed_transitions(QuoteStatus from, QuoteStatus to)
    {
        var quote = new Quote { Status = from };
        quote.MoveTo(to);
        quote.Status.Should().Be(to);
    }

    [Theory]
    [InlineData(QuoteStatus.Draft, QuoteStatus.Converted)]
    [InlineData(QuoteStatus.Rejected, QuoteStatus.Accepted)]
    [InlineData(QuoteStatus.Converted, QuoteStatus.Draft)]
    [InlineData(QuoteStatus.Expired, QuoteStatus.Accepted)]
    public void Quote_forbidden_transitions(QuoteStatus from, QuoteStatus to)
    {
        new Quote { Status = from }.Invoking(q => q.MoveTo(to)).Should().Throw<DomainException>().Where(e => e.Code == "INVALID_STATUS_TRANSITION");
    }

    [Fact]
    public void A_sent_quote_expires_after_its_validity_date_and_extending_it_revives_it()
    {
        var quote = new Quote { Status = QuoteStatus.Sent, ValidUntil = Today.AddDays(-1) };
        quote.IsExpired(Today).Should().BeTrue();
        quote.EffectiveStatus(Today).Should().Be(QuoteStatus.Expired);

        quote.ValidUntil = Today;
        quote.IsExpired(Today).Should().BeFalse("valid through its last day");
        quote.EffectiveStatus(Today).Should().Be(QuoteStatus.Sent);
    }

    [Fact]
    public void Only_a_sent_quote_expires_by_date()
    {
        new Quote { Status = QuoteStatus.Draft, ValidUntil = Today.AddDays(-10) }.IsExpired(Today).Should().BeFalse();
        new Quote { Status = QuoteStatus.Accepted, ValidUntil = Today.AddDays(-10) }.IsExpired(Today).Should().BeFalse();
        new Quote { Status = QuoteStatus.Expired }.IsExpired(Today).Should().BeTrue();
        new Quote { Status = QuoteStatus.Sent }.IsExpired(Today).Should().BeFalse("no validity date");
    }

    // ---- Order → delivery → invoice ----

    private static SalesOrder Order(SalesOrderStatus status, params (decimal Ordered, decimal Delivered, decimal Invoiced)[] lines)
    {
        var order = new SalesOrder { Status = status };
        foreach (var (q, d, i) in lines) order.Lines.Add(new SalesOrderLine { Quantity = q, DeliveredQuantity = d, InvoicedQuantity = i });
        return order;
    }

    [Theory]
    [InlineData(0, 0, SalesOrderStatus.Confirmed)]
    [InlineData(20, 0, SalesOrderStatus.PartiallyDelivered)]
    [InlineData(50, 0, SalesOrderStatus.Delivered)]
    [InlineData(50, 20, SalesOrderStatus.Delivered)]
    [InlineData(50, 50, SalesOrderStatus.Invoiced)]
    public void Order_status_follows_deliveries_then_invoicing(decimal delivered, decimal invoiced, SalesOrderStatus expected)
    {
        var order = Order(SalesOrderStatus.Confirmed, (50, delivered, invoiced), (10, delivered == 0 ? 0 : 10, invoiced == 0 ? 0 : 10));
        order.RefreshStatus();
        order.Status.Should().Be(expected);
    }

    [Fact]
    public void Invoicing_a_partial_delivery_does_not_make_the_order_invoiced()
    {
        var order = Order(SalesOrderStatus.PartiallyDelivered, (50, 30, 30));
        order.RefreshStatus();
        order.Status.Should().Be(SalesOrderStatus.PartiallyDelivered);
    }

    [Theory]
    [InlineData(SalesOrderStatus.Draft)]
    [InlineData(SalesOrderStatus.Cancelled)]
    [InlineData(SalesOrderStatus.Closed)]
    public void Draft_cancelled_and_closed_orders_keep_their_status(SalesOrderStatus status)
    {
        var order = Order(status, (50, 50, 50));
        order.RefreshStatus();
        order.Status.Should().Be(status);
    }

    // ---- Invoice payment status ----

    private static Invoice IssuedInvoice(decimal ttc) => new() { Status = InvoiceStatus.Issued, TotalTtc = ttc };

    [Fact]
    public void Invoice_status_follows_payments_and_credits()
    {
        var invoice = IssuedInvoice(3119m);
        invoice.PaidAmount = 3000m;
        invoice.RefreshPaymentStatus();
        invoice.Status.Should().Be(InvoiceStatus.PartiallyPaid);
        invoice.Balance.Should().Be(119m);

        invoice.CreditedAmount = 119m;
        invoice.RefreshPaymentStatus();
        invoice.Status.Should().Be(InvoiceStatus.Paid);
    }

    [Fact]
    public void An_invoice_with_nothing_settled_stays_issued_and_drafts_are_untouched()
    {
        var invoice = IssuedInvoice(100m);
        invoice.RefreshPaymentStatus();
        invoice.Status.Should().Be(InvoiceStatus.Issued);

        var draft = new Invoice { Status = InvoiceStatus.Draft, TotalTtc = 100m, PaidAmount = 100m };
        draft.RefreshPaymentStatus();
        draft.Status.Should().Be(InvoiceStatus.Draft);
    }

    // ---- Credit note ----

    [Fact]
    public void A_credit_note_never_credits_more_than_invoiced_and_not_yet_credited()
    {
        CreditNoteRules.Creditable(invoiced: 10, alreadyCredited: 4).Should().Be(6);
        CreditNoteRules.IsTooLarge(6, 10, 4).Should().BeFalse();
        CreditNoteRules.IsTooLarge(6.001m, 10, 4).Should().BeTrue();
        CreditNoteRules.Creditable(10, 12).Should().Be(0);
    }

    [Fact]
    public void A_credit_note_settles_what_is_still_owed_on_its_invoice_and_the_rest_stays_as_customer_credit()
    {
        CreditNoteRules.AppliedToInvoice(creditTotal: 132m, invoiceBalance: 1000m).Should().Be(132m);
        CreditNoteRules.AppliedToInvoice(132m, invoiceBalance: 50m).Should().Be(50m);
        CreditNoteRules.AppliedToInvoice(132m, invoiceBalance: 0m).Should().Be(0m, "a paid invoice: the whole credit stays available");
        CreditNoteRules.AppliedToInvoice(132m, invoiceBalance: -5m).Should().Be(0m);
    }

    [Fact]
    public void Customer_credit_available_is_what_is_neither_allocated_nor_refunded()
    {
        new CreditNote { TotalTtc = 132m, AllocatedAmount = 50m, RefundedAmount = 30m }.Available.Should().Be(52m);
    }

    [Fact]
    public void A_partial_credit_keeps_the_invoice_price_and_discount_pro_rata()
    {
        // Invoice line: 50 gloves at 78.00 HT − 5 %, VAT 20 %; 2 boxes returned.
        var credit = new CreditNote();
        credit.Lines.Add(new CreditNoteLine { Quantity = 2, UnitPriceHt = 78m, DiscountPercent = 5m, TaxRate = 20m });
        credit.Recalculate();
        credit.TotalHt.Should().Be(148.20m);
        credit.TotalTax.Should().Be(29.64m);
        credit.TotalTtc.Should().Be(177.84m);
    }

    // ---- Price lists and quantity breaks ----

    private static readonly PriceBreak[] GloveBreaks = [new(1, 80m), new(10, 76m), new(50, 72m)];

    [Theory]
    [InlineData(1, 80)]
    [InlineData(9, 80)]
    [InlineData(10, 76)]
    [InlineData(49.5, 76)]
    [InlineData(50, 72)]
    [InlineData(500, 72)]
    public void The_highest_break_reached_by_the_quantity_applies(decimal quantity, decimal expected)
    {
        PriceResolver.Resolve(GloveBreaks, quantity, basePrice: 85m).Should().Be(expected);
    }

    [Fact]
    public void A_quantity_below_one_counts_as_one_and_no_matching_break_falls_back_to_the_base_price()
    {
        PriceResolver.Resolve(GloveBreaks, 0.5m, 85m).Should().Be(80m);
        PriceResolver.Resolve([new PriceBreak(10, 76m)], 3, 85m).Should().Be(85m);
        PriceResolver.Resolve([], 100, 85m).Should().Be(85m);
    }

    // ---- Credit limit ----

    [Fact]
    public void Outstanding_is_invoices_plus_uninvoiced_minus_advances_and_credits_never_negative()
    {
        CreditLimitRule.Outstanding(invoicesBalance: 3119m, uninvoiced: 1200m, advances: 500m, availableCredit: 119m).Should().Be(3700m);
        CreditLimitRule.Outstanding(100m, 0m, 500m, 0m).Should().Be(0m);
    }

    [Fact]
    public void Reaching_the_limit_exactly_is_allowed_going_beyond_is_not()
    {
        CreditLimitRule.IsExceeded(limit: 10_000m, outstanding: 8_000m, amount: 2_000m).Should().BeFalse();
        CreditLimitRule.IsExceeded(10_000m, 8_000m, 2_000.01m).Should().BeTrue();
        CreditLimitRule.Remaining(10_000m, 8_000m).Should().Be(2_000m);
    }

    [Fact]
    public void A_limit_of_zero_means_no_limit()
    {
        CreditLimitRule.IsExceeded(0m, 1_000_000m, 1_000_000m).Should().BeFalse();
        CreditLimitRule.Remaining(0m, 500m).Should().BeNull();
    }

    // ---- Document totals ----

    [Fact]
    public void Line_amounts_apply_discount_then_vat_each_rounded_to_the_centime()
    {
        Money.ComputeLine(3, 33.335m, 0, 20).Should().Be(new LineAmounts(100.01m, 20.00m, 120.01m));
        Money.ComputeLine(1, 0.05m, 0, 10).Should().Be(new LineAmounts(0.05m, 0.01m, 0.06m), "half a centime rounds away from zero");
        Money.ComputeLine(2, 10m, 100, 20).Should().Be(new LineAmounts(0m, 0m, 0m));
    }

    [Fact]
    public void Vat_summary_per_rate_adds_up_to_the_document_totals()
    {
        var invoice = new Invoice();
        invoice.Lines.Add(new InvoiceLine { Quantity = 50, UnitPriceHt = 78m, DiscountPercent = 5m, TaxRate = 20m });
        invoice.Lines.Add(new InvoiceLine { Quantity = 3, UnitPriceHt = 145.5m, TaxRate = 7m });
        invoice.Lines.Add(new InvoiceLine { Quantity = 1, UnitPriceHt = 12.35m, TaxRate = 20m });
        invoice.Recalculate();

        var vat = DocumentTotals.VatByRate(invoice.Lines, l => l.TaxRate, l => l.TotalHt, l => l.TotalTax);
        vat.Select(v => v.Rate).Should().Equal(7m, 20m);
        vat.Should().ContainEquivalentOf(new VatBreakdown(20m, 3705m + 12.35m, 741m + 2.47m));
        vat.Should().ContainEquivalentOf(new VatBreakdown(7m, 436.50m, 30.56m));
        vat.Sum(v => v.BaseHt).Should().Be(invoice.TotalHt);
        vat.Sum(v => v.Tax).Should().Be(invoice.TotalTax);
        invoice.TotalTtc.Should().Be(invoice.TotalHt + invoice.TotalTax);
    }

    [Fact]
    public void Negative_quantity_or_out_of_range_discount_is_refused()
    {
        var act = () => Money.ComputeLine(-1, 10m, 0, 20);
        act.Should().Throw<DomainException>().Where(e => e.Code == "NEGATIVE_QUANTITY");
        act = () => Money.ComputeLine(1, 10m, 101, 20);
        act.Should().Throw<DomainException>().Where(e => e.Code == "INVALID_DISCOUNT");
    }
}
