using FluentAssertions;
using MedicalDentaire.Application.Documents;

namespace MedicalDentaire.UnitTests.Domain;

public sealed class AmountInWordsTests
{
    [Theory]
    [InlineData("0", "zéro dirham")]
    [InlineData("1", "un dirham")]
    [InlineData("2", "deux dirhams")]
    [InlineData("11", "onze dirhams")]
    [InlineData("17", "dix-sept dirhams")]
    [InlineData("21", "vingt et un dirhams")]
    [InlineData("71", "soixante et onze dirhams")]
    [InlineData("77", "soixante-dix-sept dirhams")]
    [InlineData("80", "quatre-vingts dirhams")]
    [InlineData("81", "quatre-vingt-un dirhams")]
    [InlineData("91", "quatre-vingt-onze dirhams")]
    [InlineData("100", "cent dirhams")]
    [InlineData("101", "cent un dirhams")]
    [InlineData("200", "deux cents dirhams")]
    [InlineData("201", "deux cent un dirhams")]
    [InlineData("1000", "mille dirhams")]
    [InlineData("2000", "deux mille dirhams")]
    [InlineData("80000", "quatre-vingt mille dirhams")]
    [InlineData("200000", "deux cent mille dirhams")]
    [InlineData("21000", "vingt et un mille dirhams")]
    [InlineData("1000000", "un million de dirhams")]
    [InlineData("2000000", "deux millions de dirhams")]
    [InlineData("200000000", "deux cents millions de dirhams")]
    [InlineData("1000001", "un million un dirhams")]
    [InlineData("1234.50", "mille deux cent trente-quatre dirhams et cinquante centimes")]
    [InlineData("10.01", "dix dirhams et un centime")]
    [InlineData("0.80", "quatre-vingts centimes")]
    [InlineData("440.35", "quatre cent quarante dirhams et trente-cinq centimes")]
    public void French(string amount, string expected) =>
        AmountInWords.French(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(expected);

    [Theory]
    [InlineData("0", "صفر درهم")]
    [InlineData("1", "درهم واحد")]
    [InlineData("2", "درهمان")]
    [InlineData("3", "ثلاثة دراهم")]
    [InlineData("10", "عشرة دراهم")]
    [InlineData("11", "أحد عشر درهما")]
    [InlineData("12", "اثنا عشر درهما")]
    [InlineData("21", "واحد وعشرون درهما")]
    [InlineData("100", "مائة درهم")]
    [InlineData("200", "مائتا درهم")]
    [InlineData("250", "مائتان وخمسون درهما")]
    [InlineData("1000", "ألف درهم")]
    [InlineData("2000", "ألفا درهم")]
    [InlineData("2500", "ألفان وخمسمائة درهم")]
    [InlineData("3000", "ثلاثة آلاف درهم")]
    [InlineData("11000", "أحد عشر ألف درهم")]
    [InlineData("1000000", "مليون درهم")]
    [InlineData("1234.50", "ألف ومائتان وأربعة وثلاثون درهما وخمسون سنتيما")]
    [InlineData("5.02", "خمسة دراهم وسنتيمان")]
    [InlineData("7.01", "سبعة دراهم وسنتيم واحد")]
    [InlineData("0.30", "ثلاثون سنتيما")]
    public void Arabic(string amount, string expected) =>
        AmountInWords.Arabic(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)).Should().Be(expected);

    [Fact]
    public void Amounts_are_rounded_to_the_centime() => AmountInWords.French(1.005m).Should().Be("un dirham et un centime");
}
