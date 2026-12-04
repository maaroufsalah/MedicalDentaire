using System.Reflection;

namespace MedicalDentaire.Application.Security;

/// <summary>
/// Permission catalogue, "Module.Action". Permissions are code (every endpoint references one);
/// roles are data and choose which permissions they grant.
/// </summary>
public static class Permissions
{
    public static class Settings
    {
        public const string View = "Settings.View";
        public const string Manage = "Settings.Manage";

        /// <summary>Reopens a closed accounting period (mandatory reason, audited). Given to no demo role: administrators only.</summary>
        public const string ReopenPeriod = "Settings.ReopenPeriod";
    }

    public static class Accounting
    {
        /// <summary>Compliance reports, VAT journals, accounting journals and their exports.</summary>
        public const string View = "Accounting.View";

        /// <summary>Closes an accounting period (audited).</summary>
        public const string ClosePeriod = "Accounting.ClosePeriod";
    }

    public static class Users
    {
        public const string View = "Users.View";
        public const string Manage = "Users.Manage";
        public const string ManageRoles = "Users.ManageRoles";
    }

    public static class Audit
    {
        public const string View = "Audit.View";
    }

    public static class Catalog
    {
        public const string View = "Catalog.View";
        public const string Manage = "Catalog.Manage";
        public const string Import = "Catalog.Import";
        public const string ManagePrices = "Catalog.ManagePrices";
        public const string PrintLabels = "Catalog.PrintLabels";
    }

    public static class Partners
    {
        public const string View = "Partners.View";
        public const string Manage = "Partners.Manage";
    }

    public static class Stock
    {
        public const string View = "Stock.View";
        public const string ManageWarehouses = "Stock.ManageWarehouses";
        public const string Adjust = "Stock.Adjust";

        /// <summary>Posts a drafted adjustment to stock (four-eyes: the one who drafts is not necessarily the one who posts).</summary>
        public const string ValidateAdjustment = "Stock.ValidateAdjustment";
        public const string Transfer = "Stock.Transfer";
        public const string Count = "Stock.Count";
        public const string ValidateCount = "Stock.ValidateCount";
        public const string ViewValuation = "Stock.ViewValuation";
        public const string Recall = "Stock.Recall";
    }

    public static class Purchasing
    {
        public const string View = "Purchasing.View";
        public const string ManageOrders = "Purchasing.ManageOrders";
        public const string Receive = "Purchasing.Receive";
        public const string ValidateReceipt = "Purchasing.ValidateReceipt";
        public const string ReceiveWithoutOrder = "Purchasing.ReceiveWithoutOrder";
        public const string ManageInvoices = "Purchasing.ManageInvoices";
        public const string ManageReturns = "Purchasing.ManageReturns";
    }

    public static class Sales
    {
        public const string View = "Sales.View";
        public const string ManageQuotes = "Sales.ManageQuotes";
        public const string ManageOrders = "Sales.ManageOrders";
        public const string Deliver = "Sales.Deliver";
        public const string Invoice = "Sales.Invoice";
        /// <summary>Drafts customer credit notes.</summary>
        public const string CreditNote = "Sales.CreditNote";

        /// <summary>Issues customer credit notes and allocates their excess to invoices.</summary>
        public const string ValidateCreditNote = "Sales.ValidateCreditNote";

        /// <summary>Forces a sale beyond the customer's credit limit, with a mandatory reason (audited).</summary>
        public const string OverrideCreditLimit = "Sales.OverrideCreditLimit";

        /// <summary>Ventes → Relances: overdue invoices and customer reminders (audited).</summary>
        public const string Dunning = "Sales.Dunning";
    }

    public static class Mail
    {
        /// <summary>Sends a document by e-mail, on top of the view permission of the document's module (audited).</summary>
        public const string Send = "Mail.Send";
    }

    public static class Payments
    {
        public const string View = "Payments.View";
        public const string Collect = "Payments.Collect";
        public const string Disburse = "Payments.Disburse";
    }

    public static class Cash
    {
        public const string View = "Cash.View";
        public const string Operate = "Cash.Operate";
        public const string ManageRegisters = "Cash.ManageRegisters";
        public const string Pos = "Cash.Pos";

        /// <summary>Returns at the counter: credit note, restock, refund in cash / by card or customer credit (audited).</summary>
        public const string PosReturn = "Cash.PosReturn";
    }

    public static class Deliveries
    {
        /// <summary>Sees every shipment, carrier and remittance.</summary>
        public const string View = "Deliveries.View";

        /// <summary>Creates and plans shipments, manages carriers and delivery settings.</summary>
        public const string Manage = "Deliveries.Manage";

        /// <summary>Driver: sees and acts only on the shipments assigned to him (« Ma tournée »).</summary>
        public const string Drive = "Deliveries.Drive";

        /// <summary>Records and validates cash-on-delivery remittances (creates the customer payments).</summary>
        public const string Remit = "Deliveries.Remit";
    }

    public static class Showcase
    {
        /// <summary>Edits the public homepage (« Paramètres → Site vitrine »): sections, texts, images, contact, SEO.</summary>
        public const string Manage = "Showcase.Manage";
    }

    public static class ContactRequests
    {
        /// <summary>Sees the messages left through the public homepage contact form.</summary>
        public const string View = "ContactRequests.View";

        /// <summary>Changes their follow-up status and notes.</summary>
        public const string Manage = "ContactRequests.Manage";
    }

    public static class Dashboard
    {
        public const string View = "Dashboard.View";
    }

    /// <summary>Every permission, discovered from the constants above.</summary>
    public static IReadOnlyList<string> All { get; } = typeof(Permissions)
        .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
        .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .Order(StringComparer.Ordinal)
        .ToList();
}
