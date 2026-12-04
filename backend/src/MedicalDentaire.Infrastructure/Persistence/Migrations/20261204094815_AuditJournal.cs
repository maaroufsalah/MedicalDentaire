using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "entity_label",
                table: "audit_logs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "kind",
                table: "audit_logs",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "module",
                table: "audit_logs",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "parent_id",
                table: "audit_logs",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "parent_label",
                table: "audit_logs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "parent_type",
                table: "audit_logs",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_name",
                table: "audit_logs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_role",
                table: "audit_logs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_tenant_id_parent_type_parent_id",
                table: "audit_logs",
                columns: new[] { "tenant_id", "parent_type", "parent_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_tenant_id_user_id_at",
                table: "audit_logs",
                columns: new[] { "tenant_id", "user_id", "at" });

            // Rows written before the activity journal: kind, module and actor (name and role as they are today) filled once,
            // before the table becomes append-only.
            migrationBuilder.Sql("""
                UPDATE audit_logs a SET
                    kind = CASE
                        WHEN a.action LIKE '%Created' THEN 'create'
                        WHEN a.action LIKE '%Deleted' OR a.action LIKE '%Removed' THEN 'delete'
                        WHEN a.action LIKE '%Updated' OR a.action LIKE '%Saved' OR (a.action LIKE '%Changed' AND a.action <> 'ShipmentStatusChanged') THEN 'update'
                        WHEN a.action ~ '(Validated|Confirmed|Cancelled|Issued|Closed|Opened|Converted|Posted|Blocked|Unblocked|Delivered|Returned|StatusChanged|Received|Made|Refunded|Reopened|Sent|Accepted|Rejected|Invoiced|Allocated|Overridden)$' THEN 'status'
                        ELSE 'other' END,
                    module = CASE
                        WHEN a.entity_type IN ('Product','ProductVariant','Barcode','PriceList','PriceListItem','UnitOfMeasure','Brand','Category') THEN 'catalog'
                        WHEN a.entity_type IN ('Customer','Supplier','Partner','Contact','Address','CustomerTypePriceList') THEN 'partners'
                        WHEN a.entity_type IN ('PurchaseOrder','PurchaseOrderLine','GoodsReceipt','GoodsReceiptLine','SupplierInvoice','SupplierInvoiceLine','SupplierReturn',
                                               'SupplierReturnLine','SupplierCreditNote','SupplierCreditNoteLine','SupplierCreditAllocation','PurchasePriceVariance') THEN 'purchasing'
                        WHEN a.entity_type IN ('Quote','QuoteLine','SalesOrder','SalesOrderLine','DeliveryNote','DeliveryNoteLine','Invoice','InvoiceLine','CreditNote',
                                               'CreditNoteLine','CreditNoteAllocation') THEN 'sales'
                        WHEN a.entity_type IN ('Warehouse','Location','Lot','SerialNumber','StockAdjustment','StockAdjustmentLine','StockTransfer','StockTransferLine',
                                               'InventoryCount','InventoryCountLine') THEN 'stock'
                        WHEN a.entity_type IN ('Payment','PaymentAllocation','CashRegister','CashSession','CashMovement','PosSale') THEN 'payments'
                        WHEN a.entity_type IN ('Carrier','DeliverySettings','Shipment','ShipmentDeliveryNote','CodRemittance','CodRemittanceLine') THEN 'deliveries'
                        WHEN a.entity_type IN ('AccountingSettings','AccountMapping','PeriodClosure') THEN 'accounting'
                        WHEN a.entity_type IN ('User','Role','RolePermission') THEN 'users'
                        ELSE 'settings' END,
                    user_name = (SELECT u.full_name FROM users u WHERE u.id = a.user_id),
                    user_role = (SELECT string_agg(r.name, ', ' ORDER BY r.name) FROM user_roles ur JOIN roles r ON r.id = ur.role_id WHERE ur.user_id = a.user_id);
                """);

            // The activity journal is append-only: nothing in the application updates or deletes it, and the database
            // refuses it too (same guard as the stock journal; only the demo-guide reset lifts it, inside its transaction).
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION audit_logs_immutable() RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'audit_logs is append-only (% refused)', TG_OP;
                END;
                $$ LANGUAGE plpgsql;
                CREATE TRIGGER trg_audit_logs_immutable
                    BEFORE UPDATE OR DELETE ON audit_logs
                    FOR EACH ROW EXECUTE FUNCTION audit_logs_immutable();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_audit_logs_immutable ON audit_logs; DROP FUNCTION IF EXISTS audit_logs_immutable();");

            migrationBuilder.DropIndex(
                name: "ix_audit_logs_tenant_id_parent_type_parent_id",
                table: "audit_logs");

            migrationBuilder.DropIndex(
                name: "ix_audit_logs_tenant_id_user_id_at",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "entity_label",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "module",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "parent_id",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "parent_label",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "parent_type",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "user_name",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "user_role",
                table: "audit_logs");
        }
    }
}
