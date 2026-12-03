using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccountingCatalogView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The accountant enters supplier invoices and credit notes by scanning or picking products: existing
            // Accounting roles get catalogue read access, like the role template does for new tenants.
            migrationBuilder.Sql("""
                INSERT INTO role_permissions (role_id, permission, tenant_id)
                SELECT id, 'Catalog.View', tenant_id FROM roles WHERE normalized_name = 'ACCOUNTING'
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not removed: an administrator may have granted it on purpose before this migration.
        }
    }
}
