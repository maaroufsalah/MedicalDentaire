using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SupplierCreditNotesAndCreditLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_allocations_target",
                table: "payment_allocations");

            migrationBuilder.AddColumn<decimal>(
                name: "credited_amount",
                table: "supplier_invoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "credit_override_reason",
                table: "sales_orders",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "credit_note_id",
                table: "payment_allocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_amount",
                table: "credit_notes",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "credit_note_allocations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    credit_note_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    allocation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_note_allocations", x => x.id);
                    table.CheckConstraint("ck_credit_note_allocations_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_credit_note_allocations_credit_notes_credit_note_id",
                        column: x => x.credit_note_id,
                        principalTable: "credit_notes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_credit_note_allocations_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "supplier_credit_notes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    supplier_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_return_id = table.Column<Guid>(type: "uuid", nullable: true),
                    validated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    allocated_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    number = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    document_date = table.Column<DateOnly>(type: "date", nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    total_ht = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    total_tax = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    total_ttc = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_supplier_credit_notes", x => x.id);
                    table.ForeignKey(
                        name: "fk_supplier_credit_notes_supplier_invoices_supplier_invoice_id",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_credit_notes_supplier_returns_supplier_return_id",
                        column: x => x.supplier_return_id,
                        principalTable: "supplier_returns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_credit_notes_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_price_variances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    variant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    goods_receipt_id = table.Column<Guid>(type: "uuid", nullable: true),
                    goods_receipt_line_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_credit_note_id = table.Column<Guid>(type: "uuid", nullable: true),
                    variance_date = table.Column<DateOnly>(type: "date", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    stock_quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit_difference = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    stock_adjustment = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    average_cost_before = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    average_cost_after = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purchase_price_variances", x => x.id);
                    table.ForeignKey(
                        name: "fk_purchase_price_variances_goods_receipt_lines_goods_receipt_",
                        column: x => x.goods_receipt_line_id,
                        principalTable: "goods_receipt_lines",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_price_variances_goods_receipts_goods_receipt_id",
                        column: x => x.goods_receipt_id,
                        principalTable: "goods_receipts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_price_variances_supplier_credit_notes_supplier_cre",
                        column: x => x.supplier_credit_note_id,
                        principalTable: "supplier_credit_notes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_price_variances_supplier_invoices_supplier_invoice",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_price_variances_variants_variant_id",
                        column: x => x.variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "supplier_credit_allocations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_credit_note_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    allocation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_supplier_credit_allocations", x => x.id);
                    table.CheckConstraint("ck_supplier_credit_allocations_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_supplier_credit_allocations_supplier_credit_notes_supplier_",
                        column: x => x.supplier_credit_note_id,
                        principalTable: "supplier_credit_notes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_credit_allocations_supplier_invoices_supplier_invo",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "supplier_credit_note_line",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_credit_note_id = table.Column<Guid>(type: "uuid", nullable: false),
                    goods_receipt_line_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    variant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit_price_ht = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discount_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    tax_rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    total_ht = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    total_tax = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    total_ttc = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_supplier_credit_note_line", x => x.id);
                    table.ForeignKey(
                        name: "fk_supplier_credit_note_line_goods_receipt_lines_goods_receipt",
                        column: x => x.goods_receipt_line_id,
                        principalTable: "goods_receipt_lines",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_credit_note_line_supplier_credit_notes_supplier_cr",
                        column: x => x.supplier_credit_note_id,
                        principalTable: "supplier_credit_notes",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_supplier_credit_note_line_variants_variant_id",
                        column: x => x.variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_credit_note_id",
                table: "payment_allocations",
                column: "credit_note_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_allocations_target",
                table: "payment_allocations",
                sql: "num_nonnulls(invoice_id, supplier_invoice_id, credit_note_id) = 1");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_credit_note_id",
                table: "credit_note_allocations",
                column: "credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_invoice_id",
                table: "credit_note_allocations",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_tenant_id",
                table: "credit_note_allocations",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_goods_receipt_id",
                table: "purchase_price_variances",
                column: "goods_receipt_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_goods_receipt_line_id",
                table: "purchase_price_variances",
                column: "goods_receipt_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_supplier_credit_note_id",
                table: "purchase_price_variances",
                column: "supplier_credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_supplier_invoice_id",
                table: "purchase_price_variances",
                column: "supplier_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id",
                table: "purchase_price_variances",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id_variance_date",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "variance_date" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_variant_id",
                table: "purchase_price_variances",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_allocations_supplier_credit_note_id",
                table: "supplier_credit_allocations",
                column: "supplier_credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_allocations_supplier_invoice_id",
                table: "supplier_credit_allocations",
                column: "supplier_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_allocations_tenant_id",
                table: "supplier_credit_allocations",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_goods_receipt_line_id",
                table: "supplier_credit_note_line",
                column: "goods_receipt_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_supplier_credit_note_id",
                table: "supplier_credit_note_line",
                column: "supplier_credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_tenant_id",
                table: "supplier_credit_note_line",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_variant_id",
                table: "supplier_credit_note_line",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_supplier_id",
                table: "supplier_credit_notes",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_supplier_invoice_id",
                table: "supplier_credit_notes",
                column: "supplier_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_supplier_return_id",
                table: "supplier_credit_notes",
                column: "supplier_return_id",
                unique: true,
                filter: "supplier_return_id IS NOT NULL AND status <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_tenant_id",
                table: "supplier_credit_notes",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_tenant_id_document_date",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "document_date" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_tenant_id_number",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "number" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_credit_notes_credit_note_id",
                table: "payment_allocations",
                column: "credit_note_id",
                principalTable: "credit_notes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Customer credit notes: refunded_amount used to hold the part applied to the credited invoice. It becomes
            // allocated_amount (with its allocation row), and refunded_amount now means money actually paid back.
            migrationBuilder.Sql("""
                INSERT INTO credit_note_allocations (id, tenant_id, credit_note_id, invoice_id, amount, allocation_date, created_at)
                SELECT gen_random_uuid(), tenant_id, id, invoice_id, refunded_amount, document_date, COALESCE(issued_at, created_at)
                FROM credit_notes WHERE status = 'Issued' AND refunded_amount > 0;
                UPDATE credit_notes SET allocated_amount = refunded_amount, refunded_amount = 0 WHERE refunded_amount > 0;
                """);

            // Validation rights split off (DEC-01): roles that could act before keep the right to validate.
            migrationBuilder.Sql("""
                INSERT INTO role_permissions (role_id, permission, tenant_id)
                SELECT role_id, 'Sales.ValidateCreditNote', tenant_id FROM role_permissions WHERE permission = 'Sales.CreditNote'
                ON CONFLICT DO NOTHING;
                INSERT INTO role_permissions (role_id, permission, tenant_id)
                SELECT role_id, 'Stock.ValidateAdjustment', tenant_id FROM role_permissions WHERE permission = 'Stock.Adjust'
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE credit_notes SET refunded_amount = allocated_amount WHERE allocated_amount > 0;");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_credit_notes_credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropTable(
                name: "credit_note_allocations");

            migrationBuilder.DropTable(
                name: "purchase_price_variances");

            migrationBuilder.DropTable(
                name: "supplier_credit_allocations");

            migrationBuilder.DropTable(
                name: "supplier_credit_note_line");

            migrationBuilder.DropTable(
                name: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_allocations_target",
                table: "payment_allocations");

            migrationBuilder.DropColumn(
                name: "credited_amount",
                table: "supplier_invoices");

            migrationBuilder.DropColumn(
                name: "credit_override_reason",
                table: "sales_orders");

            migrationBuilder.DropColumn(
                name: "credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropColumn(
                name: "allocated_amount",
                table: "credit_notes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_allocations_target",
                table: "payment_allocations",
                sql: "(invoice_id IS NULL) <> (supplier_invoice_id IS NULL)");
        }
    }
}
