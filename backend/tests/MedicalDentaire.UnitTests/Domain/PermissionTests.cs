using FluentAssertions;
using MedicalDentaire.Application.Security;

namespace MedicalDentaire.UnitTests.Domain;

public sealed class PermissionTests
{
    [Fact]
    public void Catalogue_is_discovered_and_uses_module_dot_action()
    {
        Permissions.All.Should().Contain(Permissions.Purchasing.ReceiveWithoutOrder);
        Permissions.All.Should().OnlyContain(p => p.Split('.', StringSplitOptions.None).Length == 2);
        Permissions.All.Should().OnlyHaveUniqueItems();
    }
}
