using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Palettes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "preferred_palette",
                table: "users",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "allow_user_palette",
                table: "company_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: true); // Existing tenants keep letting users pick their palette.

            migrationBuilder.AddColumn<string>(
                name: "default_palette",
                table: "company_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "preferred_palette",
                table: "users");

            migrationBuilder.DropColumn(
                name: "allow_user_palette",
                table: "company_profiles");

            migrationBuilder.DropColumn(
                name: "default_palette",
                table: "company_profiles");
        }
    }
}
