using FluentAssertions;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Infrastructure.Identity;
using MedicalDentaire.Infrastructure.Persistence.Seeding;

namespace MedicalDentaire.UnitTests.Core;

/// <summary>
/// Permission matrix of the default roles (demo and new tenants), checked against the role guides of the knowledge base
/// (docs/knowledge/fr/roles): what each role must be able to do, and the separations of duties it must keep.
/// </summary>
public sealed class RolePermissionMatrixTests
{
    private static IReadOnlyCollection<string> Role(string name) => DemoSeeder.RoleTemplates[name];

    public static TheoryData<string> Roles => new(DemoSeeder.RoleTemplates.Keys);

    [Theory]
    [MemberData(nameof(Roles))]
    public void Templates_only_use_known_permissions_without_duplicates(string role)
    {
        Role(role).Should().BeSubsetOf(Permissions.All);
        Role(role).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Every_demo_user_has_a_role_template()
    {
        DemoSeeder.DemoUsers.Select(u => u.Role).Should().OnlyContain(r => DemoSeeder.RoleTemplates.ContainsKey(r));
        DemoSeeder.RoleTemplates[AuthService.AdministratorRole].Should().BeEmpty("administrators get every permission implicitly");
    }

    [Fact]
    public void Only_the_administrator_manages_users_roles_settings_and_sensitive_overrides()
    {
        string[] adminOnly =
        [
            Permissions.Users.ManageRoles, Permissions.Sales.OverrideCreditLimit, Permissions.Purchasing.ReceiveWithoutOrder,
        ];
        foreach (var (role, permissions) in DemoSeeder.RoleTemplates.Where(r => r.Key != AuthService.AdministratorRole))
        {
            permissions.Should().NotContain(adminOnly, role);
            permissions.Should().NotContain(p => p.StartsWith("Users.", StringComparison.Ordinal), role);
        }
    }

    [Fact]
    public void Driver_sees_only_his_route()
    {
        Role("Driver").Should().Equal(Permissions.Deliveries.Drive);
    }

    [Fact]
    public void Warehouse_receives_and_delivers_but_neither_adjusts_validates_counts_nor_sees_values()
    {
        Role("Warehouse").Should().Contain([Permissions.Purchasing.Receive, Permissions.Purchasing.ValidateReceipt, Permissions.Sales.Deliver,
            Permissions.Stock.Transfer, Permissions.Stock.Count, Permissions.Stock.Recall]);
        Role("Warehouse").Should().NotContain([Permissions.Stock.Adjust, Permissions.Stock.ValidateAdjustment, Permissions.Stock.ValidateCount,
            Permissions.Stock.ViewValuation, Permissions.Payments.Collect, Permissions.Payments.Disburse]);
    }

    [Fact]
    public void Stock_manager_validates_counts_and_adjustments()
    {
        Role("StockManager").Should().Contain([Permissions.Stock.Adjust, Permissions.Stock.ValidateAdjustment, Permissions.Stock.ValidateCount,
            Permissions.Stock.ViewValuation]);
        Role("StockManager").Should().NotContain([Permissions.Payments.Collect, Permissions.Payments.Disburse, Permissions.Sales.Invoice]);
    }

    [Fact]
    public void Sales_sells_and_collects_but_never_pays_out_nor_validates_its_own_credit_notes()
    {
        Role("Sales").Should().Contain([Permissions.Sales.ManageQuotes, Permissions.Sales.ManageOrders, Permissions.Sales.Invoice,
            Permissions.Sales.CreditNote, Permissions.Payments.Collect]);
        Role("Sales").Should().NotContain([Permissions.Payments.Disburse, Permissions.Sales.ValidateCreditNote, Permissions.Stock.ViewValuation,
            Permissions.Purchasing.ManageOrders]);
    }

    [Fact]
    public void Purchasing_orders_and_pays_suppliers_but_does_not_collect()
    {
        Role("Purchasing").Should().Contain([Permissions.Purchasing.ManageOrders, Permissions.Purchasing.ManageInvoices,
            Permissions.Purchasing.ManageReturns, Permissions.Payments.Disburse]);
        Role("Purchasing").Should().NotContain([Permissions.Payments.Collect, Permissions.Sales.Invoice, Permissions.Cash.Operate]);
    }

    [Fact]
    public void Cashier_runs_the_till_and_returns_but_cannot_pay_out_or_credit()
    {
        Role("Cashier").Should().Contain([Permissions.Cash.Operate, Permissions.Cash.Pos, Permissions.Cash.PosReturn, Permissions.Payments.Collect]);
        Role("Cashier").Should().NotContain([Permissions.Payments.Disburse, Permissions.Sales.CreditNote, Permissions.Sales.ValidateCreditNote,
            Permissions.Cash.ManageRegisters]);
    }

    [Fact]
    public void Accounting_settles_validates_credit_notes_and_closes_periods_but_does_not_touch_stock_or_orders()
    {
        Role("Accounting").Should().Contain([Permissions.Payments.Collect, Permissions.Payments.Disburse, Permissions.Sales.ValidateCreditNote,
            Permissions.Accounting.View, Permissions.Accounting.ClosePeriod, Permissions.Purchasing.ManageInvoices, Permissions.Audit.View]);
        Role("Accounting").Should().NotContain([Permissions.Stock.Adjust, Permissions.Purchasing.ManageOrders, Permissions.Sales.ManageOrders,
            Permissions.Cash.Operate]);
    }
}
