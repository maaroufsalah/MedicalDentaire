using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ComplianceAccounting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "stamp_duty",
                table: "payments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "stamp_duty_charged_to_customer",
                table: "payments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "account_mappings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    account = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_mappings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "accounting_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    stamp_duty_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    stamp_duty_rate = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    stamp_duty_rounding = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    stamp_duty_minimum = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    stamp_duty_charged_to_customer = table.Column<bool>(type: "boolean", nullable: false),
                    default_payment_days = table.Column<int>(type: "integer", nullable: false),
                    aging_buckets = table.Column<List<int>>(type: "integer[]", nullable: false),
                    late_fine_first_month_rate = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    late_fine_next_month_rate = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    vat_regime = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    deductible_vat_on_payment = table.Column<bool>(type: "boolean", nullable: false),
                    lock_date = table.Column<DateOnly>(type: "date", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounting_settings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "period_closures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    previous_lock_date = table.Column<DateOnly>(type: "date", nullable: true),
                    lock_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_period_closures", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_account_mappings_tenant_id",
                table: "account_mappings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_mappings_tenant_id_key",
                table: "account_mappings",
                columns: new[] { "tenant_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounting_settings_tenant_id",
                table: "accounting_settings",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_period_closures_tenant_id",
                table: "period_closures",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_period_closures_tenant_id_at",
                table: "period_closures",
                columns: new[] { "tenant_id", "at" });

            // Law 69-21 (D72): every posted invoice gets a due date; old ones without a term take the default 60 days.
            migrationBuilder.Sql("UPDATE invoices SET due_date = document_date + 60 WHERE due_date IS NULL AND status <> 'Draft';");
            migrationBuilder.Sql("UPDATE supplier_invoices SET due_date = document_date + 60 WHERE due_date IS NULL AND status <> 'Draft';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_mappings");

            migrationBuilder.DropTable(
                name: "accounting_settings");

            migrationBuilder.DropTable(
                name: "period_closures");

            migrationBuilder.DropColumn(
                name: "stamp_duty",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "stamp_duty_charged_to_customer",
                table: "payments");
        }
    }
}
