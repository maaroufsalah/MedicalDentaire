using FluentAssertions;
using MedicalDentaire.Domain.Settings;

namespace MedicalDentaire.UnitTests.Core;

public sealed class NumberingTests
{
    private static DocumentSequence Sequence(DocumentType type, long next = 1, int padding = 5) =>
        new() { DocumentType = type, Year = 2026, Prefix = DocumentSequence.DefaultPrefix(type), NextNumber = next, Padding = padding };

    [Fact]
    public void Yearly_documents_are_prefix_year_and_padded_number()
    {
        var invoices = Sequence(DocumentType.Invoice);
        invoices.Take().Should().Be("FA-2026-00001");
        invoices.Take().Should().Be("FA-2026-00002");
        invoices.NextNumber.Should().Be(3);
    }

    [Fact]
    public void Numbers_are_consecutive_without_gaps()
    {
        var sequence = Sequence(DocumentType.Invoice, next: 41);
        var numbers = Enumerable.Range(0, 100).Select(_ => sequence.Take()).ToList();
        numbers.Should().OnlyHaveUniqueItems();
        numbers.Select(n => int.Parse(n[^5..], System.Globalization.CultureInfo.InvariantCulture)).Should().Equal(Enumerable.Range(41, 100));
    }

    [Fact]
    public void Padding_grows_past_its_width_instead_of_truncating()
    {
        Sequence(DocumentType.DeliveryNote, next: 123456).Take().Should().Be("BL-2026-123456");
        Sequence(DocumentType.Quote, next: 7, padding: 3).Take().Should().Be("DV-2026-007");
    }

    [Fact]
    public void Partner_codes_are_not_yearly_and_internal_barcodes_are_bare_numbers()
    {
        Sequence(DocumentType.Customer, next: 42).Take().Should().Be("CL00042");
        Sequence(DocumentType.Supplier, next: 7).Take().Should().Be("FR00007");
        Sequence(DocumentType.InternalBarcode, next: 2000000000123).Take().Should().Be("2000000000123");
    }

    [Theory]
    [InlineData(DocumentType.PurchaseOrder, "BC")]
    [InlineData(DocumentType.GoodsReceipt, "BR")]
    [InlineData(DocumentType.SupplierInvoice, "FF")]
    [InlineData(DocumentType.SupplierReturn, "RF")]
    [InlineData(DocumentType.SupplierCreditNote, "AVF")]
    [InlineData(DocumentType.Quote, "DV")]
    [InlineData(DocumentType.SalesOrder, "CMD")]
    [InlineData(DocumentType.DeliveryNote, "BL")]
    [InlineData(DocumentType.Invoice, "FA")]
    [InlineData(DocumentType.CreditNote, "AV")]
    [InlineData(DocumentType.PaymentIn, "ENC")]
    [InlineData(DocumentType.PaymentOut, "DEC")]
    [InlineData(DocumentType.StockAdjustment, "AJ")]
    [InlineData(DocumentType.StockTransfer, "TR")]
    [InlineData(DocumentType.InventoryCount, "INV")]
    [InlineData(DocumentType.CashSession, "CS")]
    public void Default_prefixes(DocumentType type, string prefix)
    {
        DocumentSequence.DefaultPrefix(type).Should().Be(prefix);
    }

    [Fact]
    public void Every_document_type_has_a_distinct_prefix()
    {
        var prefixes = Enum.GetValues<DocumentType>().Where(t => t != DocumentType.InternalBarcode).Select(DocumentSequence.DefaultPrefix).ToList();
        prefixes.Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
    }
}
