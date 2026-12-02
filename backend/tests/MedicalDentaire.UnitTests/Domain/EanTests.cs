using FluentAssertions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Catalog;

namespace MedicalDentaire.UnitTests.Domain;

public sealed class EanTests
{
    [Theory]
    [InlineData("4006381333931")] // EAN-13
    [InlineData("96385074")]      // EAN-8
    [InlineData("036000291452")]  // UPC-A
    public void Valid_gtins_pass(string code) => Ean.IsValidGtin(code).Should().BeTrue();

    [Fact]
    public void Wrong_check_digit_fails() => Ean.IsValidGtin("4006381333932").Should().BeFalse();

    [Fact]
    public void Internal_code_uses_prefix_counter_and_valid_check_digit()
    {
        var code = Ean.Internal("21", 42);
        code.Should().HaveLength(13).And.StartWith("210000000042");
        Ean.IsValidGtin(code).Should().BeTrue();
    }

    [Fact]
    public void Internal_prefix_must_be_in_restricted_range()
    {
        var act = () => Ean.Internal("61", 1);
        act.Should().Throw<DomainException>();
    }
}
