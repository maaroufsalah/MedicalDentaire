using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// PostgreSQL row-level security (D141): every table with a tenant_id column gets ENABLE + FORCE ROW LEVEL SECURITY and
    /// the tenant_isolation policy (rows of the tenant set in app.tenant_id only, inserts and updates checked the same
    /// way; no tenant set → no row, no insert). Plus the SECURITY DEFINER lookups the application needs before a tenant
    /// is known. Runs as the migration role (owner, BYPASSRLS); the API connects as the application role.
    /// </summary>
    public partial class RowLevelSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(TenantRlsSql.ApplyPolicies);
            migrationBuilder.Sql(TenantRlsSql.CreateLookupFunctions);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(TenantRlsSql.DropLookupFunctions);
            migrationBuilder.Sql(TenantRlsSql.DropPolicies);
        }
    }
}
