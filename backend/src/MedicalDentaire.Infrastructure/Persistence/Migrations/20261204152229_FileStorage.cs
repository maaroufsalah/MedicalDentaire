using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FileStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_stored_files_photo_file_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_stored_files_photo_file_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_stored_files_signature_file_id",
                table: "shipments");

            migrationBuilder.AddColumn<bool>(
                name: "show_legal_mentions",
                table: "showcase_sites",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "show_prices",
                table: "showcase_sites",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_featured_on_site",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "image_file_id",
                table: "categories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_visible_on_site",
                table: "categories",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "site_description",
                table: "categories",
                type: "character varying(1200)",
                maxLength: 1200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "site_description_ar",
                table: "categories",
                type: "character varying(1200)",
                maxLength: 1200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "site_order",
                table: "categories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "file_objects",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    variant = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    storage_key = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    original_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    is_public = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_file_objects", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "showcase_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    title_ar = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    description = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: true),
                    description_ar = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: true),
                    icon = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_visible = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_showcase_services", x => x.id);
                });

            // Existing files keep their id (foreign keys and stored references stay valid) and are classified by use.
            // Their bytes stay at the legacy key until the storage worker moves them under tenants/{tenantId}/… and hashes them.
            migrationBuilder.Sql("""
                INSERT INTO file_objects (id, category, storage_key, original_name, content_type, size, sha256, is_public, is_deleted,
                                          tenant_id, created_at, created_by, updated_at, updated_by)
                SELECT id, CASE WHEN is_public THEN 'Showcase' ELSE 'Attachment' END, key, left(file_name, 200), content_type, size, '', is_public, false,
                       tenant_id, created_at, created_by, updated_at, updated_by
                FROM stored_files;

                UPDATE file_objects f SET category = 'Branding', variant = 'primary', entity_type = 'CompanyProfile', entity_id = c.id
                FROM company_profiles c WHERE c.logo_file_id = f.id;
                UPDATE file_objects f SET category = 'Branding', variant = 'favicon', entity_type = 'CompanyProfile', entity_id = c.id
                FROM company_profiles c WHERE c.favicon_file_id = f.id AND f.variant IS NULL;
                UPDATE file_objects f SET entity_type = 'GoodsReceiptLine', entity_id = l.id
                FROM goods_receipt_lines l WHERE l.photo_file_id = f.id;
                UPDATE file_objects f SET entity_type = 'Shipment', entity_id = s.id
                FROM shipments s WHERE s.signature_file_id = f.id OR s.photo_file_id = f.id;
                UPDATE file_objects f SET category = 'ProductImage', is_public = true, entity_type = 'Product', entity_id = p.id
                FROM products p WHERE p.image_file_id = f.id;
                """);

            migrationBuilder.DropColumn(
                name: "favicon_file_id",
                table: "company_profiles");

            migrationBuilder.DropColumn(
                name: "logo_file_id",
                table: "company_profiles");

            migrationBuilder.DropTable(
                name: "stored_files");

            migrationBuilder.CreateIndex(
                name: "ix_categories_image_file_id",
                table: "categories",
                column: "image_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_storage_key",
                table: "file_objects",
                column: "storage_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_tenant_id",
                table: "file_objects",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_tenant_id_category_entity_type_entity_id",
                table: "file_objects",
                columns: new[] { "tenant_id", "category", "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ux_file_objects_document_archive",
                table: "file_objects",
                columns: new[] { "tenant_id", "entity_type", "entity_id", "variant" },
                unique: true,
                filter: "category = 'Document' AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_showcase_services_tenant_id",
                table: "showcase_services",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_showcase_services_tenant_id_sort_order",
                table: "showcase_services",
                columns: new[] { "tenant_id", "sort_order" });

            migrationBuilder.AddForeignKey(
                name: "fk_categories_files_image_file_id",
                table: "categories",
                column: "image_file_id",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_file_objects_photo_file_id",
                table: "goods_receipt_lines",
                column: "photo_file_id",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_file_objects_photo_file_id",
                table: "shipments",
                column: "photo_file_id",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_file_objects_signature_file_id",
                table: "shipments",
                column: "signature_file_id",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_categories_files_image_file_id",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_file_objects_photo_file_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_file_objects_photo_file_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_file_objects_signature_file_id",
                table: "shipments");

            migrationBuilder.DropTable(
                name: "file_objects");

            migrationBuilder.DropTable(
                name: "showcase_services");

            migrationBuilder.DropIndex(
                name: "ix_categories_image_file_id",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "show_legal_mentions",
                table: "showcase_sites");

            migrationBuilder.DropColumn(
                name: "show_prices",
                table: "showcase_sites");

            migrationBuilder.DropColumn(
                name: "is_featured_on_site",
                table: "products");

            migrationBuilder.DropColumn(
                name: "image_file_id",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "is_visible_on_site",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "site_description",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "site_description_ar",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "site_order",
                table: "categories");

            migrationBuilder.AddColumn<Guid>(
                name: "favicon_file_id",
                table: "company_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "logo_file_id",
                table: "company_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "stored_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_type = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    file_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_public = table.Column<bool>(type: "boolean", nullable: false),
                    key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stored_files", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stored_files_tenant_id",
                table: "stored_files",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_stored_files_photo_file_id",
                table: "goods_receipt_lines",
                column: "photo_file_id",
                principalTable: "stored_files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_stored_files_photo_file_id",
                table: "shipments",
                column: "photo_file_id",
                principalTable: "stored_files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_stored_files_signature_file_id",
                table: "shipments",
                column: "signature_file_id",
                principalTable: "stored_files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
