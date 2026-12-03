using FluentAssertions;
using FluentValidation;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Domain.Partners;

namespace MedicalDentaire.UnitTests.Domain;

public sealed class ValidationTests
{
    private static readonly DateOnly Day = new(2026, 3, 10);

    private static LineInput Line(decimal quantity = 1, decimal price = 10, decimal discount = 0) => new(null, Guid.NewGuid(), quantity, price, discount);

    private static PartnerDto Partner(string? ice = null, string? phone = null, string name = "Clinique") =>
        new(null, null, name, ice, null, null, null, phone, null, null, null, null, true, CustomerType.Clinic, null, null, 0m, [], []);

    private static IEnumerable<string> Codes<T>(AbstractValidator<T> validator, T instance) =>
        validator.Validate(instance).Errors.Select(e => e.ErrorCode);

    [Theory]
    [InlineData("001234567000089", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("12345678901234", false)]
    [InlineData("0012345670000AB", false)]
    public void Ice_must_have_15_digits(string? ice, bool valid)
    {
        var codes = Codes(new SavePartnerValidator(), new SavePartner(PartnerKind.Customer, Partner(ice)));
        codes.Contains(ValidationCodes.IceFormat).Should().Be(!valid);
    }

    [Theory]
    [InlineData("+212 522 00 00 00", true)]
    [InlineData("0661-123456", true)]
    [InlineData("call me", false)]
    public void Phone_format_is_checked(string phone, bool valid)
    {
        var codes = Codes(new SavePartnerValidator(), new SavePartner(PartnerKind.Customer, Partner(phone: phone)));
        codes.Contains(ValidationCodes.PhoneFormat).Should().Be(!valid);
    }

    [Fact]
    public void Partner_name_is_limited_to_its_column_size()
    {
        var result = new SavePartnerValidator().Validate(new SavePartner(PartnerKind.Customer, Partner(name: new string('x', 201))));
        result.Errors.Should().ContainSingle(e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "Partner.Name");
    }

    [Fact]
    public void Document_lines_need_positive_quantity_non_negative_price_and_a_discount_between_0_and_100()
    {
        var invoice = new SaveInvoice(null, Guid.NewGuid(), Day, null, null, [Line(quantity: 0), Line(price: -1), Line(discount: 101)]);
        var failed = new SaveInvoiceValidator().Validate(invoice).Errors.Select(e => e.PropertyName).ToList();

        failed.Should().BeEquivalentTo("Lines[0].Quantity", "Lines[1].UnitPriceHt", "Lines[2].DiscountPercent");
    }

    [Fact]
    public void Due_date_cannot_precede_the_document_date()
    {
        Codes(new SaveInvoiceValidator(), new SaveInvoice(null, Guid.NewGuid(), Day, Day.AddDays(-1), null, [Line()]))
            .Should().Contain(ValidationCodes.DueBeforeDocumentDate);
        Codes(new SaveSupplierInvoiceValidator(), new SaveSupplierInvoice(null, Guid.NewGuid(), null, Day, Day.AddDays(-1), null, [Line()]))
            .Should().Contain(ValidationCodes.DueBeforeDocumentDate);
        new SaveInvoiceValidator().Validate(new SaveInvoice(null, Guid.NewGuid(), Day, Day, null, [Line()])).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Quote_validity_cannot_precede_the_quote_date()
    {
        Codes(new QuoteLinesValidator(), new SaveQuote(null, Guid.NewGuid(), Day, Day.AddDays(-1), null, [Line()]))
            .Should().Contain(ValidationCodes.ValidUntilBeforeDate);
    }

    [Fact]
    public void Purchase_order_notes_are_limited()
    {
        var order = new SavePurchaseOrder(null, Guid.NewGuid(), Guid.NewGuid(), Day, null, new string('n', ValidationRules.DocumentNotes + 1), [Line()]);
        new SavePurchaseOrderValidator().Validate(order).Errors.Should().ContainSingle(e => e.PropertyName == "Notes");
    }
}
