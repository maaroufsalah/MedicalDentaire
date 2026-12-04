using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

/// <summary>The guard itself needs no database: these run without the API fixture.</summary>
public sealed class TestDatabaseGuardTests
{
    [Theory]
    [InlineData("Host=localhost;Port=15432;Database=medicaldentaire_dev;Username=x")]
    [InlineData("Host=localhost;Port=15432;Database=medicaldentaire_recette;Username=x")]
    [InlineData("Host=localhost;Port=15432;Database=medicaldentaire;Username=x")]
    [InlineData("Host=localhost;Port=15432;Database=medicaldentaire_test_dev;Username=x")]
    [InlineData("Host=localhost;Port=15432;Username=x")]
    public void Anything_but_a_test_database_is_refused(string connectionString)
    {
        var act = () => ApiFactory.EnsureTestDatabase(connectionString);
        act.Should().Throw<InvalidOperationException>().WithMessage("*_test*");
    }

    [Fact]
    public void A_database_named_test_is_accepted()
    {
        var act = () => ApiFactory.EnsureTestDatabase("Host=localhost;Port=15432;Database=medicaldentaire_test;Username=x");
        act.Should().NotThrow();
    }

    [Fact]
    public void Leftover_schemas_are_recognised_by_age_and_legacy_names_are_flagged()
    {
        var now = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

        ApiFactory.IsLeftoverSchema("it_20261204050000_abcdef12", now, out var legacy).Should().BeTrue();
        legacy.Should().BeFalse();
        ApiFactory.IsLeftoverSchema("it_20261204110000_abcdef12", now, out _).Should().BeFalse("a run of one hour ago may still be running");
        ApiFactory.IsLeftoverSchema("it_0123456789ab", now, out legacy).Should().BeTrue();
        legacy.Should().BeTrue();
        ApiFactory.IsLeftoverSchema("public", now, out _).Should().BeFalse();
        ApiFactory.IsLeftoverSchema("tenant_it_x", now, out _).Should().BeFalse();
    }
}
