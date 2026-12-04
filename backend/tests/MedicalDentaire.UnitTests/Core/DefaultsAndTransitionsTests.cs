using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Stock;

namespace MedicalDentaire.UnitTests.Core;

/// <summary>Starting states of core documents and the shared status guard.</summary>
public sealed class DefaultsAndTransitionsTests
{
    [Fact]
    public void Operations_are_only_allowed_in_the_expected_statuses()
    {
        var act = () => Transitions.EnsureIn(CreditNoteStatus.Issued, CreditNoteStatus.Draft);
        act.Should().Throw<DomainException>().Where(e => e.Code == "INVALID_STATUS" && (string?)e.Params["status"] == "Issued");
        var allowed = () => Transitions.EnsureIn(ReceiptStatus.Draft, ReceiptStatus.Draft, ReceiptStatus.Validated);
        allowed.Should().NotThrow();
    }

    [Fact]
    public void Documents_start_as_drafts()
    {
        new PurchaseOrder().Status.Should().Be(PurchaseOrderStatus.Draft);
        new GoodsReceipt().Status.Should().Be(ReceiptStatus.Draft);
        new SupplierInvoice().Status.Should().Be(SupplierInvoiceStatus.Draft);
        new SupplierCreditNote().Status.Should().Be(SupplierCreditNoteStatus.Draft);
        new Quote().Status.Should().Be(QuoteStatus.Draft);
        new SalesOrder().Status.Should().Be(SalesOrderStatus.Draft);
        new DeliveryNote().Status.Should().Be(DeliveryStatus.Draft);
        new Invoice().Status.Should().Be(InvoiceStatus.Draft);
        new CreditNote().Status.Should().Be(CreditNoteStatus.Draft);
        new StockAdjustment().Status.Should().Be(OperationStatus.Draft);
        new StockTransfer().Status.Should().Be(OperationStatus.Draft);
        new InventoryCount().Status.Should().Be(CountStatus.Open);
    }

    [Fact]
    public void Stock_objects_start_usable()
    {
        new Lot().Status.Should().Be(LotStatus.Active);
        new SerialNumber().Status.Should().Be(SerialStatus.InStock);
        new StockReservation().Status.Should().Be(ReservationStatus.Active);
        new Location().Kind.Should().Be(LocationKind.Storage);
        new Warehouse().Locations.Should().BeEmpty();
    }

    [Fact]
    public void Cash_defaults_a_session_opens_and_the_till_offers_the_usual_modes()
    {
        new CashSession().Status.Should().Be(CashSessionStatus.Open);
        new CashRegister().IsActive.Should().BeTrue();
        var pos = new PosSettings();
        pos.PaymentMethods.Should().Equal("Cash", "Card", "Cheque", "Transfer");
        pos.QuickAmounts.Should().Equal(100m, 200m, 500m);
        pos.CategoryIds.Should().BeEmpty("every category is shown");
        pos.AutoPrint.Should().BeTrue();
        pos.TicketWidth.Should().Be(TicketWidth.Mm80);
    }
}
