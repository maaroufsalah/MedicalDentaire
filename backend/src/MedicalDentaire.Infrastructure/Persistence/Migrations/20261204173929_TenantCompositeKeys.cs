using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TenantCompositeKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_addresses_customers_customer_id",
                table: "addresses");

            migrationBuilder.DropForeignKey(
                name: "fk_addresses_suppliers_supplier_id",
                table: "addresses");

            migrationBuilder.DropForeignKey(
                name: "fk_barcodes_product_variants_variant_id",
                table: "barcodes");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_movements_cash_sessions_cash_session_id",
                table: "cash_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_movements_payments_payment_id",
                table: "cash_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_registers_warehouses_warehouse_id",
                table: "cash_registers");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_sessions_cash_registers_cash_register_id",
                table: "cash_sessions");

            migrationBuilder.DropForeignKey(
                name: "fk_categories_categories_parent_id",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "fk_categories_files_image_file_id",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittance_lines_cod_remittances_cod_remittance_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittance_lines_payments_payment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittance_lines_shipments_shipment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittances_asp_net_users_driver_id",
                table: "cod_remittances");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittances_carriers_carrier_id",
                table: "cod_remittances");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittances_cash_sessions_cash_session_id",
                table: "cod_remittances");

            migrationBuilder.DropForeignKey(
                name: "fk_contacts_customers_customer_id",
                table: "contacts");

            migrationBuilder.DropForeignKey(
                name: "fk_contacts_suppliers_supplier_id",
                table: "contacts");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_allocations_credit_notes_credit_note_id",
                table: "credit_note_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_allocations_invoices_invoice_id",
                table: "credit_note_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_credit_notes_credit_note_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_invoice_lines_invoice_line_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_lots_lot_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_variants_variant_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_notes_customers_customer_id",
                table: "credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_notes_invoices_invoice_id",
                table: "credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_notes_warehouses_warehouse_id",
                table: "credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_customer_type_price_lists_price_lists_price_list_id",
                table: "customer_type_price_lists");

            migrationBuilder.DropForeignKey(
                name: "fk_customers_payment_terms_payment_term_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "fk_customers_price_lists_price_list_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_delivery_notes_delivery_note_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_locations_location_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_lots_lot_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_sales_order_lines_sales_order_line_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_variants_variant_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_notes_customers_customer_id",
                table: "delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_notes_sales_orders_sales_order_id",
                table: "delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_notes_warehouses_warehouse_id",
                table: "delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_settings_variants_fee_variant_id",
                table: "delivery_settings");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_line_serials_goods_receipt_lines_goods_receip",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_line_serials_serial_numbers_serial_number_id",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_file_objects_photo_file_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_goods_receipts_goods_receipt_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_locations_location_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_lots_lot_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_purchase_order_lines_purchase_order_lin",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_variants_variant_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipts_purchase_orders_purchase_order_id",
                table: "goods_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipts_suppliers_supplier_id",
                table: "goods_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipts_warehouses_warehouse_id",
                table: "goods_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_inventory_counts_count_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_locations_location_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_lots_lot_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_variants_variant_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_counts_warehouses_warehouse_id",
                table: "inventory_counts");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_delivery_note_lines_delivery_note_line_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_invoices_invoice_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_sales_order_lines_sales_order_line_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_shipments_shipment_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_variants_variant_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoices_customers_customer_id",
                table: "invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_invoices_sales_orders_sales_order_id",
                table: "invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_locations_warehouses_warehouse_id",
                table: "locations");

            migrationBuilder.DropForeignKey(
                name: "fk_lots_variants_variant_id",
                table: "lots");

            migrationBuilder.DropForeignKey(
                name: "fk_outbound_email_attachments_outbound_emails_outbound_email_id",
                table: "outbound_email_attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_outbound_email_documents_outbound_emails_outbound_email_id",
                table: "outbound_email_documents");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_credit_notes_credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_invoices_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_payments_payment_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_supplier_invoices_supplier_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payments_cash_sessions_cash_session_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "fk_payments_customers_customer_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "fk_payments_suppliers_supplier_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "fk_price_list_items_price_lists_price_list_id",
                table: "price_list_items");

            migrationBuilder.DropForeignKey(
                name: "fk_price_list_items_variants_variant_id",
                table: "price_list_items");

            migrationBuilder.DropForeignKey(
                name: "fk_product_variants_products_product_id",
                table: "product_variants");

            migrationBuilder.DropForeignKey(
                name: "fk_products_brands_brand_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_products_categories_category_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_products_tax_rates_tax_rate_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_products_units_unit_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_order_lines_purchase_orders_purchase_order_id",
                table: "purchase_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_order_lines_variants_variant_id",
                table: "purchase_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_orders_suppliers_supplier_id",
                table: "purchase_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_orders_warehouses_warehouse_id",
                table: "purchase_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_goods_receipt_lines_goods_receipt_",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_goods_receipts_goods_receipt_id",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_supplier_credit_notes_supplier_cre",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_supplier_invoices_supplier_invoice",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_variants_variant_id",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_quote_line_quotes_quote_id",
                table: "quote_line");

            migrationBuilder.DropForeignKey(
                name: "fk_quote_line_variants_variant_id",
                table: "quote_line");

            migrationBuilder.DropForeignKey(
                name: "fk_quotes_customers_customer_id",
                table: "quotes");

            migrationBuilder.DropForeignKey(
                name: "fk_role_permissions_roles_role_id",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_order_lines_quote_line_quote_line_id",
                table: "sales_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_order_lines_sales_orders_sales_order_id",
                table: "sales_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_order_lines_variants_variant_id",
                table: "sales_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_customers_customer_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_price_lists_price_list_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_quotes_quote_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_warehouses_warehouse_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_serial_numbers_locations_location_id",
                table: "serial_numbers");

            migrationBuilder.DropForeignKey(
                name: "fk_serial_numbers_lots_lot_id",
                table: "serial_numbers");

            migrationBuilder.DropForeignKey(
                name: "fk_serial_numbers_variants_variant_id",
                table: "serial_numbers");

            migrationBuilder.DropForeignKey(
                name: "fk_shipment_delivery_notes_delivery_notes_delivery_note_id",
                table: "shipment_delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_shipment_delivery_notes_shipments_shipment_id",
                table: "shipment_delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_shipment_events_shipments_shipment_id",
                table: "shipment_events");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_asp_net_users_driver_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_carriers_carrier_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_cod_remittances_cod_remittance_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_customers_customer_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_file_objects_photo_file_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_file_objects_signature_file_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustment_line_locations_location_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustment_line_stock_adjustments_adjustment_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustment_line_variants_variant_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustments_warehouses_warehouse_id",
                table: "stock_adjustments");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_levels_locations_location_id",
                table: "stock_levels");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_levels_lots_lot_id",
                table: "stock_levels");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_levels_variants_variant_id",
                table: "stock_levels");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_locations_from_location_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_locations_to_location_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_lots_lot_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_serial_numbers_serial_number_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_variants_variant_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_reservations_stock_levels_stock_level_id",
                table: "stock_reservations");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_locations_from_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_locations_to_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_lots_lot_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_stock_transfers_transfer_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_variants_variant_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfers_warehouses_from_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfers_warehouses_to_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_allocations_supplier_credit_notes_supplier_",
                table: "supplier_credit_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_allocations_supplier_invoices_supplier_invo",
                table: "supplier_credit_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_note_line_goods_receipt_lines_goods_receipt",
                table: "supplier_credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_note_line_supplier_credit_notes_supplier_cr",
                table: "supplier_credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_note_line_variants_variant_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_notes_supplier_invoices_supplier_invoice_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_notes_supplier_returns_supplier_return_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_notes_suppliers_supplier_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoice_line_goods_receipt_lines_goods_receipt_lin",
                table: "supplier_invoice_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoice_line_supplier_invoices_supplier_invoice_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoice_line_variants_variant_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoices_suppliers_supplier_id",
                table: "supplier_invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_return_line_goods_receipt_lines_goods_receipt_line",
                table: "supplier_return_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_return_line_supplier_returns_supplier_return_id",
                table: "supplier_return_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_returns_goods_receipts_goods_receipt_id",
                table: "supplier_returns");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_returns_suppliers_supplier_id",
                table: "supplier_returns");

            migrationBuilder.DropForeignKey(
                name: "fk_suppliers_payment_terms_payment_term_id",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "ix_suppliers_payment_term_id",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "ix_supplier_returns_goods_receipt_id",
                table: "supplier_returns");

            migrationBuilder.DropIndex(
                name: "ix_supplier_returns_supplier_id",
                table: "supplier_returns");

            migrationBuilder.DropIndex(
                name: "ix_supplier_return_line_goods_receipt_line_id",
                table: "supplier_return_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_return_line_supplier_return_id",
                table: "supplier_return_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoices_supplier_id",
                table: "supplier_invoices");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoice_line_goods_receipt_line_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoice_line_supplier_invoice_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoice_line_variant_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_notes_supplier_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_notes_supplier_invoice_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_notes_supplier_return_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_note_line_goods_receipt_line_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_note_line_supplier_credit_note_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_note_line_variant_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_allocations_supplier_credit_note_id",
                table: "supplier_credit_allocations");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_allocations_supplier_invoice_id",
                table: "supplier_credit_allocations");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfers_from_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfers_to_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_from_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_lot_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_to_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_transfer_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_variant_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_reservations_stock_level_id",
                table: "stock_reservations");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_from_location_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_lot_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_serial_number_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_to_location_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_variant_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_levels_location_id",
                table: "stock_levels");

            migrationBuilder.DropIndex(
                name: "ix_stock_levels_lot_id",
                table: "stock_levels");

            migrationBuilder.DropIndex(
                name: "ix_stock_levels_variant_id",
                table: "stock_levels");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustments_warehouse_id",
                table: "stock_adjustments");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustment_line_adjustment_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustment_line_location_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustment_line_variant_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropIndex(
                name: "ix_shipments_carrier_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_cod_remittance_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_customer_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_driver_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_photo_file_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_signature_file_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipment_delivery_notes_shipment_id_delivery_note_id",
                table: "shipment_delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_serial_numbers_location_id",
                table: "serial_numbers");

            migrationBuilder.DropIndex(
                name: "ix_serial_numbers_lot_id",
                table: "serial_numbers");

            migrationBuilder.DropIndex(
                name: "ix_serial_numbers_variant_id",
                table: "serial_numbers");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_customer_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_price_list_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_quote_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_warehouse_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_order_lines_quote_line_id",
                table: "sales_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_sales_order_lines_sales_order_id",
                table: "sales_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_sales_order_lines_variant_id",
                table: "sales_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_quotes_customer_id",
                table: "quotes");

            migrationBuilder.DropIndex(
                name: "ix_quote_line_quote_id",
                table: "quote_line");

            migrationBuilder.DropIndex(
                name: "ix_quote_line_variant_id",
                table: "quote_line");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_goods_receipt_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_goods_receipt_line_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_supplier_credit_note_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_supplier_invoice_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_variant_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_orders_supplier_id",
                table: "purchase_orders");

            migrationBuilder.DropIndex(
                name: "ix_purchase_orders_warehouse_id",
                table: "purchase_orders");

            migrationBuilder.DropIndex(
                name: "ix_purchase_order_lines_purchase_order_id",
                table: "purchase_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_purchase_order_lines_variant_id",
                table: "purchase_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_products_brand_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_category_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_tax_rate_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_unit_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_product_variants_product_id",
                table: "product_variants");

            migrationBuilder.DropIndex(
                name: "ix_price_list_items_price_list_id",
                table: "price_list_items");

            migrationBuilder.DropIndex(
                name: "ix_price_list_items_variant_id",
                table: "price_list_items");

            migrationBuilder.DropIndex(
                name: "ix_payments_cash_session_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payments_customer_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payments_supplier_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_payment_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_supplier_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_outbound_email_documents_outbound_email_id",
                table: "outbound_email_documents");

            migrationBuilder.DropIndex(
                name: "ix_outbound_email_attachments_outbound_email_id",
                table: "outbound_email_attachments");

            migrationBuilder.DropIndex(
                name: "ix_lots_variant_id",
                table: "lots");

            migrationBuilder.DropIndex(
                name: "ix_locations_warehouse_id",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "ix_invoices_customer_id",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_sales_order_id",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_uuid",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_delivery_note_line_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_invoice_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_sales_order_line_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_shipment_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_variant_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_counts_warehouse_id",
                table: "inventory_counts");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_count_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_location_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_lot_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_variant_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipts_purchase_order_id",
                table: "goods_receipts");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipts_supplier_id",
                table: "goods_receipts");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipts_warehouse_id",
                table: "goods_receipts");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_goods_receipt_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_location_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_lot_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_photo_file_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_purchase_order_line_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_variant_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_line_serials_serial_number_id",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropIndex(
                name: "ix_delivery_settings_fee_variant_id",
                table: "delivery_settings");

            migrationBuilder.DropIndex(
                name: "ix_delivery_notes_customer_id",
                table: "delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_delivery_notes_sales_order_id",
                table: "delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_delivery_notes_warehouse_id",
                table: "delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_delivery_note_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_location_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_lot_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_sales_order_line_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_variant_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_customers_payment_term_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_customers_price_list_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_customer_type_price_lists_price_list_id",
                table: "customer_type_price_lists");

            migrationBuilder.DropIndex(
                name: "ix_credit_notes_customer_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_notes_invoice_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_notes_warehouse_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_credit_note_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_invoice_line_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_lot_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_variant_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_allocations_credit_note_id",
                table: "credit_note_allocations");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_allocations_invoice_id",
                table: "credit_note_allocations");

            migrationBuilder.DropIndex(
                name: "ix_contacts_customer_id",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_contacts_supplier_id",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittances_carrier_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittances_cash_session_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittances_driver_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittance_lines_cod_remittance_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittance_lines_payment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittance_lines_shipment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropIndex(
                name: "ix_categories_image_file_id",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "ix_categories_parent_id",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "ix_cash_sessions_cash_register_id",
                table: "cash_sessions");

            migrationBuilder.DropIndex(
                name: "ix_cash_registers_warehouse_id",
                table: "cash_registers");

            migrationBuilder.DropIndex(
                name: "ix_cash_movements_cash_session_id",
                table: "cash_movements");

            migrationBuilder.DropIndex(
                name: "ix_cash_movements_payment_id",
                table: "cash_movements");

            migrationBuilder.DropIndex(
                name: "ix_barcodes_variant_id",
                table: "barcodes");

            migrationBuilder.DropIndex(
                name: "ix_addresses_customer_id",
                table: "addresses");

            migrationBuilder.DropIndex(
                name: "ix_addresses_supplier_id",
                table: "addresses");

            migrationBuilder.AddUniqueConstraint(
                name: "ak_warehouses_tenant_id_id",
                table: "warehouses",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_users_tenant_id_id",
                table: "users",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_units_tenant_id_id",
                table: "units",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_tax_rates_tenant_id_id",
                table: "tax_rates",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_suppliers_tenant_id_id",
                table: "suppliers",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_supplier_returns_tenant_id_id",
                table: "supplier_returns",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_supplier_invoices_tenant_id_id",
                table: "supplier_invoices",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_supplier_credit_notes_tenant_id_id",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_stock_transfers_tenant_id_id",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_stock_levels_tenant_id_id",
                table: "stock_levels",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_stock_adjustments_tenant_id_id",
                table: "stock_adjustments",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_shipments_tenant_id_id",
                table: "shipments",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_serial_numbers_tenant_id_id",
                table: "serial_numbers",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_sales_orders_tenant_id_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_sales_order_lines_tenant_id_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_roles_tenant_id_id",
                table: "roles",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_quotes_tenant_id_id",
                table: "quotes",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_quote_line_tenant_id_id",
                table: "quote_line",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_purchase_orders_tenant_id_id",
                table: "purchase_orders",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_purchase_order_lines_tenant_id_id",
                table: "purchase_order_lines",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_products_tenant_id_id",
                table: "products",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_product_variants_tenant_id_id",
                table: "product_variants",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_price_lists_tenant_id_id",
                table: "price_lists",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_payments_tenant_id_id",
                table: "payments",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_payment_terms_tenant_id_id",
                table: "payment_terms",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_outbound_emails_tenant_id_id",
                table: "outbound_emails",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_lots_tenant_id_id",
                table: "lots",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_locations_tenant_id_id",
                table: "locations",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_invoices_tenant_id_id",
                table: "invoices",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_invoice_lines_tenant_id_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_inventory_counts_tenant_id_id",
                table: "inventory_counts",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_goods_receipts_tenant_id_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_goods_receipt_lines_tenant_id_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_file_objects_tenant_id_id",
                table: "file_objects",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_delivery_notes_tenant_id_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_delivery_note_lines_tenant_id_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_customers_tenant_id_id",
                table: "customers",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_credit_notes_tenant_id_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_cod_remittances_tenant_id_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_categories_tenant_id_id",
                table: "categories",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_cash_sessions_tenant_id_id",
                table: "cash_sessions",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_cash_registers_tenant_id_id",
                table: "cash_registers",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_carriers_tenant_id_id",
                table: "carriers",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "ak_brands_tenant_id_id",
                table: "brands",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_suppliers_tenant_id_payment_term_id",
                table: "suppliers",
                columns: new[] { "tenant_id", "payment_term_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_returns_tenant_id_goods_receipt_id",
                table: "supplier_returns",
                columns: new[] { "tenant_id", "goods_receipt_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_returns_tenant_id_supplier_id",
                table: "supplier_returns",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_return_line_tenant_id_goods_receipt_line_id",
                table: "supplier_return_line",
                columns: new[] { "tenant_id", "goods_receipt_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_return_line_tenant_id_supplier_return_id",
                table: "supplier_return_line",
                columns: new[] { "tenant_id", "supplier_return_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoices_tenant_id_supplier_id",
                table: "supplier_invoices",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_line_tenant_id_goods_receipt_line_id",
                table: "supplier_invoice_line",
                columns: new[] { "tenant_id", "goods_receipt_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_line_tenant_id_supplier_invoice_id",
                table: "supplier_invoice_line",
                columns: new[] { "tenant_id", "supplier_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_line_tenant_id_variant_id",
                table: "supplier_invoice_line",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_tenant_id_supplier_id",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_tenant_id_supplier_invoice_id",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "supplier_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_notes_tenant_id_supplier_return_id",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "supplier_return_id" },
                unique: true,
                filter: "supplier_return_id IS NOT NULL AND status <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_tenant_id_goods_receipt_line_id",
                table: "supplier_credit_note_line",
                columns: new[] { "tenant_id", "goods_receipt_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_tenant_id_supplier_credit_note_id",
                table: "supplier_credit_note_line",
                columns: new[] { "tenant_id", "supplier_credit_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_tenant_id_variant_id",
                table: "supplier_credit_note_line",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_allocations_tenant_id_supplier_credit_note_",
                table: "supplier_credit_allocations",
                columns: new[] { "tenant_id", "supplier_credit_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_allocations_tenant_id_supplier_invoice_id",
                table: "supplier_credit_allocations",
                columns: new[] { "tenant_id", "supplier_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfers_tenant_id_from_warehouse_id",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "from_warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfers_tenant_id_to_warehouse_id",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "to_warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_tenant_id_from_location_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "from_location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_tenant_id_lot_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_tenant_id_to_location_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "to_location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_tenant_id_transfer_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "transfer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_tenant_id_variant_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_reservations_tenant_id_stock_level_id",
                table: "stock_reservations",
                columns: new[] { "tenant_id", "stock_level_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_tenant_id_from_location_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "from_location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_tenant_id_serial_number_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "serial_number_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_tenant_id_to_location_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "to_location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_levels_tenant_id_location_id",
                table: "stock_levels",
                columns: new[] { "tenant_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_levels_tenant_id_lot_id",
                table: "stock_levels",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustments_tenant_id_warehouse_id",
                table: "stock_adjustments",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustment_line_tenant_id_adjustment_id",
                table: "stock_adjustment_line",
                columns: new[] { "tenant_id", "adjustment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustment_line_tenant_id_location_id",
                table: "stock_adjustment_line",
                columns: new[] { "tenant_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustment_line_tenant_id_variant_id",
                table: "stock_adjustment_line",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipments_tenant_id_carrier_id",
                table: "shipments",
                columns: new[] { "tenant_id", "carrier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipments_tenant_id_cod_remittance_id",
                table: "shipments",
                columns: new[] { "tenant_id", "cod_remittance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipments_tenant_id_customer_id",
                table: "shipments",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipments_tenant_id_photo_file_id",
                table: "shipments",
                columns: new[] { "tenant_id", "photo_file_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipments_tenant_id_signature_file_id",
                table: "shipments",
                columns: new[] { "tenant_id", "signature_file_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipment_events_tenant_id_shipment_id",
                table: "shipment_events",
                columns: new[] { "tenant_id", "shipment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipment_delivery_notes_tenant_id_delivery_note_id",
                table: "shipment_delivery_notes",
                columns: new[] { "tenant_id", "delivery_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_shipment_delivery_notes_tenant_id_shipment_id_delivery_note",
                table: "shipment_delivery_notes",
                columns: new[] { "tenant_id", "shipment_id", "delivery_note_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_serial_numbers_tenant_id_location_id",
                table: "serial_numbers",
                columns: new[] { "tenant_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_serial_numbers_tenant_id_lot_id",
                table: "serial_numbers",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_tenant_id_customer_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_tenant_id_price_list_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "price_list_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_tenant_id_quote_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "quote_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_tenant_id_warehouse_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_order_lines_tenant_id_quote_line_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "quote_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_order_lines_tenant_id_sales_order_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "sales_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sales_order_lines_tenant_id_variant_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_role_permissions_tenant_id_role_id",
                table: "role_permissions",
                columns: new[] { "tenant_id", "role_id" });

            migrationBuilder.CreateIndex(
                name: "ix_quotes_tenant_id_customer_id",
                table: "quotes",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_quote_line_tenant_id_quote_id",
                table: "quote_line",
                columns: new[] { "tenant_id", "quote_id" });

            migrationBuilder.CreateIndex(
                name: "ix_quote_line_tenant_id_variant_id",
                table: "quote_line",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id_goods_receipt_id",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "goods_receipt_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id_goods_receipt_line_id",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "goods_receipt_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id_supplier_credit_note_id",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "supplier_credit_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id_supplier_invoice_id",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "supplier_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_price_variances_tenant_id_variant_id",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_tenant_id_supplier_id",
                table: "purchase_orders",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_tenant_id_warehouse_id",
                table: "purchase_orders",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_lines_tenant_id_purchase_order_id",
                table: "purchase_order_lines",
                columns: new[] { "tenant_id", "purchase_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_lines_tenant_id_variant_id",
                table: "purchase_order_lines",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_products_tenant_id_brand_id",
                table: "products",
                columns: new[] { "tenant_id", "brand_id" });

            migrationBuilder.CreateIndex(
                name: "ix_products_tenant_id_category_id",
                table: "products",
                columns: new[] { "tenant_id", "category_id" });

            migrationBuilder.CreateIndex(
                name: "ix_products_tenant_id_tax_rate_id",
                table: "products",
                columns: new[] { "tenant_id", "tax_rate_id" });

            migrationBuilder.CreateIndex(
                name: "ix_products_tenant_id_unit_id",
                table: "products",
                columns: new[] { "tenant_id", "unit_id" });

            migrationBuilder.CreateIndex(
                name: "ix_product_variants_tenant_id_product_id",
                table: "product_variants",
                columns: new[] { "tenant_id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "ix_price_list_items_tenant_id_variant_id",
                table: "price_list_items",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payments_tenant_id_cash_session_id",
                table: "payments",
                columns: new[] { "tenant_id", "cash_session_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payments_tenant_id_customer_id",
                table: "payments",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payments_tenant_id_supplier_id",
                table: "payments",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_tenant_id_credit_note_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "credit_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_tenant_id_invoice_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_tenant_id_payment_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "payment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_tenant_id_supplier_invoice_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "supplier_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_email_documents_tenant_id_outbound_email_id",
                table: "outbound_email_documents",
                columns: new[] { "tenant_id", "outbound_email_id" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_email_attachments_tenant_id_outbound_email_id",
                table: "outbound_email_attachments",
                columns: new[] { "tenant_id", "outbound_email_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoices_tenant_id_customer_id",
                table: "invoices",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoices_tenant_id_sales_order_id",
                table: "invoices",
                columns: new[] { "tenant_id", "sales_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoices_tenant_id_uuid",
                table: "invoices",
                columns: new[] { "tenant_id", "uuid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_tenant_id_delivery_note_line_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "delivery_note_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_tenant_id_invoice_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_tenant_id_sales_order_line_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "sales_order_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_tenant_id_shipment_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "shipment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_tenant_id_variant_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_counts_tenant_id_warehouse_id",
                table: "inventory_counts",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_tenant_id_count_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "count_id" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_tenant_id_location_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_tenant_id_lot_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_tenant_id_variant_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipts_tenant_id_purchase_order_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "purchase_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipts_tenant_id_supplier_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipts_tenant_id_warehouse_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_tenant_id_goods_receipt_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "goods_receipt_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_tenant_id_location_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_tenant_id_lot_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_tenant_id_photo_file_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "photo_file_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_tenant_id_purchase_order_line_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "purchase_order_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_tenant_id_variant_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_line_serials_tenant_id_goods_receipt_line_id",
                table: "goods_receipt_line_serials",
                columns: new[] { "tenant_id", "goods_receipt_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_line_serials_tenant_id_serial_number_id",
                table: "goods_receipt_line_serials",
                columns: new[] { "tenant_id", "serial_number_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_settings_tenant_id_fee_variant_id",
                table: "delivery_settings",
                columns: new[] { "tenant_id", "fee_variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_notes_tenant_id_customer_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_notes_tenant_id_sales_order_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "sales_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_notes_tenant_id_warehouse_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_tenant_id_delivery_note_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "delivery_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_tenant_id_location_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_tenant_id_lot_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_tenant_id_sales_order_line_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "sales_order_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_tenant_id_variant_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_customers_tenant_id_payment_term_id",
                table: "customers",
                columns: new[] { "tenant_id", "payment_term_id" });

            migrationBuilder.CreateIndex(
                name: "ix_customers_tenant_id_price_list_id",
                table: "customers",
                columns: new[] { "tenant_id", "price_list_id" });

            migrationBuilder.CreateIndex(
                name: "ix_customer_type_price_lists_tenant_id_price_list_id",
                table: "customer_type_price_lists",
                columns: new[] { "tenant_id", "price_list_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_tenant_id_customer_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_tenant_id_invoice_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_tenant_id_warehouse_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_tenant_id_credit_note_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "credit_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_tenant_id_invoice_line_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "invoice_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_tenant_id_lot_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "lot_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_tenant_id_variant_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_tenant_id_credit_note_id",
                table: "credit_note_allocations",
                columns: new[] { "tenant_id", "credit_note_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_tenant_id_invoice_id",
                table: "credit_note_allocations",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_contacts_tenant_id_customer_id",
                table: "contacts",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_contacts_tenant_id_supplier_id",
                table: "contacts",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittances_tenant_id_carrier_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "carrier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittances_tenant_id_cash_session_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "cash_session_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittances_tenant_id_driver_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "driver_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittance_lines_tenant_id_cod_remittance_id",
                table: "cod_remittance_lines",
                columns: new[] { "tenant_id", "cod_remittance_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittance_lines_tenant_id_payment_id",
                table: "cod_remittance_lines",
                columns: new[] { "tenant_id", "payment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittance_lines_tenant_id_shipment_id",
                table: "cod_remittance_lines",
                columns: new[] { "tenant_id", "shipment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_categories_tenant_id_image_file_id",
                table: "categories",
                columns: new[] { "tenant_id", "image_file_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cash_registers_tenant_id_warehouse_id",
                table: "cash_registers",
                columns: new[] { "tenant_id", "warehouse_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cash_movements_tenant_id_cash_session_id",
                table: "cash_movements",
                columns: new[] { "tenant_id", "cash_session_id" });

            migrationBuilder.CreateIndex(
                name: "ix_cash_movements_tenant_id_payment_id",
                table: "cash_movements",
                columns: new[] { "tenant_id", "payment_id" });

            migrationBuilder.CreateIndex(
                name: "ix_barcodes_tenant_id_variant_id",
                table: "barcodes",
                columns: new[] { "tenant_id", "variant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_addresses_tenant_id_customer_id",
                table: "addresses",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_addresses_tenant_id_supplier_id",
                table: "addresses",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_addresses_customers_tenant_id_customer_id",
                table: "addresses",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_addresses_suppliers_tenant_id_supplier_id",
                table: "addresses",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_barcodes_product_variants_tenant_id_variant_id",
                table: "barcodes",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_cash_movements_cash_sessions_tenant_id_cash_session_id",
                table: "cash_movements",
                columns: new[] { "tenant_id", "cash_session_id" },
                principalTable: "cash_sessions",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_cash_movements_payments_tenant_id_payment_id",
                table: "cash_movements",
                columns: new[] { "tenant_id", "payment_id" },
                principalTable: "payments",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cash_registers_warehouses_tenant_id_warehouse_id",
                table: "cash_registers",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cash_sessions_cash_registers_tenant_id_cash_register_id",
                table: "cash_sessions",
                columns: new[] { "tenant_id", "cash_register_id" },
                principalTable: "cash_registers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_categories_categories_tenant_id_parent_id",
                table: "categories",
                columns: new[] { "tenant_id", "parent_id" },
                principalTable: "categories",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_categories_file_objects_tenant_id_image_file_id",
                table: "categories",
                columns: new[] { "tenant_id", "image_file_id" },
                principalTable: "file_objects",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittance_lines_cod_remittances_tenant_id_cod_remittan",
                table: "cod_remittance_lines",
                columns: new[] { "tenant_id", "cod_remittance_id" },
                principalTable: "cod_remittances",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittance_lines_payments_tenant_id_payment_id",
                table: "cod_remittance_lines",
                columns: new[] { "tenant_id", "payment_id" },
                principalTable: "payments",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittance_lines_shipments_tenant_id_shipment_id",
                table: "cod_remittance_lines",
                columns: new[] { "tenant_id", "shipment_id" },
                principalTable: "shipments",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittances_carriers_tenant_id_carrier_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "carrier_id" },
                principalTable: "carriers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittances_cash_sessions_tenant_id_cash_session_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "cash_session_id" },
                principalTable: "cash_sessions",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittances_users_tenant_id_driver_id",
                table: "cod_remittances",
                columns: new[] { "tenant_id", "driver_id" },
                principalTable: "users",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contacts_customers_tenant_id_customer_id",
                table: "contacts",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_contacts_suppliers_tenant_id_supplier_id",
                table: "contacts",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_allocations_credit_notes_tenant_id_credit_note_",
                table: "credit_note_allocations",
                columns: new[] { "tenant_id", "credit_note_id" },
                principalTable: "credit_notes",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_allocations_invoices_tenant_id_invoice_id",
                table: "credit_note_allocations",
                columns: new[] { "tenant_id", "invoice_id" },
                principalTable: "invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_credit_notes_tenant_id_credit_note_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "credit_note_id" },
                principalTable: "credit_notes",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_invoice_lines_tenant_id_invoice_line_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "invoice_line_id" },
                principalTable: "invoice_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_lots_tenant_id_lot_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_product_variants_tenant_id_variant_id",
                table: "credit_note_line",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_notes_customers_tenant_id_customer_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_notes_invoices_tenant_id_invoice_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "invoice_id" },
                principalTable: "invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_notes_warehouses_tenant_id_warehouse_id",
                table: "credit_notes",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customer_type_price_lists_price_lists_tenant_id_price_list_",
                table: "customer_type_price_lists",
                columns: new[] { "tenant_id", "price_list_id" },
                principalTable: "price_lists",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customers_payment_terms_tenant_id_payment_term_id",
                table: "customers",
                columns: new[] { "tenant_id", "payment_term_id" },
                principalTable: "payment_terms",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customers_price_lists_tenant_id_price_list_id",
                table: "customers",
                columns: new[] { "tenant_id", "price_list_id" },
                principalTable: "price_lists",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_delivery_notes_tenant_id_delivery_note_",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "delivery_note_id" },
                principalTable: "delivery_notes",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_locations_tenant_id_location_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_lots_tenant_id_lot_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_product_variants_tenant_id_variant_id",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_sales_order_lines_tenant_id_sales_order",
                table: "delivery_note_lines",
                columns: new[] { "tenant_id", "sales_order_line_id" },
                principalTable: "sales_order_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_notes_customers_tenant_id_customer_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_notes_sales_orders_tenant_id_sales_order_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "sales_order_id" },
                principalTable: "sales_orders",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_notes_warehouses_tenant_id_warehouse_id",
                table: "delivery_notes",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_settings_product_variants_tenant_id_fee_variant_id",
                table: "delivery_settings",
                columns: new[] { "tenant_id", "fee_variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_line_serials_goods_receipt_lines_tenant_id_go",
                table: "goods_receipt_line_serials",
                columns: new[] { "tenant_id", "goods_receipt_line_id" },
                principalTable: "goods_receipt_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_line_serials_serial_numbers_tenant_id_serial_",
                table: "goods_receipt_line_serials",
                columns: new[] { "tenant_id", "serial_number_id" },
                principalTable: "serial_numbers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_file_objects_tenant_id_photo_file_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "photo_file_id" },
                principalTable: "file_objects",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_goods_receipts_tenant_id_goods_receipt_",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "goods_receipt_id" },
                principalTable: "goods_receipts",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_locations_tenant_id_location_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_lots_tenant_id_lot_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_product_variants_tenant_id_variant_id",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_purchase_order_lines_tenant_id_purchase",
                table: "goods_receipt_lines",
                columns: new[] { "tenant_id", "purchase_order_line_id" },
                principalTable: "purchase_order_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipts_purchase_orders_tenant_id_purchase_order_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "purchase_order_id" },
                principalTable: "purchase_orders",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipts_suppliers_tenant_id_supplier_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipts_warehouses_tenant_id_warehouse_id",
                table: "goods_receipts",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_inventory_counts_tenant_id_count_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "count_id" },
                principalTable: "inventory_counts",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_locations_tenant_id_location_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_lots_tenant_id_lot_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_product_variants_tenant_id_variant_id",
                table: "inventory_count_lines",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_counts_warehouses_tenant_id_warehouse_id",
                table: "inventory_counts",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_delivery_note_lines_tenant_id_delivery_note_l",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "delivery_note_line_id" },
                principalTable: "delivery_note_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_invoices_tenant_id_invoice_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "invoice_id" },
                principalTable: "invoices",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_product_variants_tenant_id_variant_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_sales_order_lines_tenant_id_sales_order_line_",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "sales_order_line_id" },
                principalTable: "sales_order_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_shipments_tenant_id_shipment_id",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "shipment_id" },
                principalTable: "shipments",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoices_customers_tenant_id_customer_id",
                table: "invoices",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoices_sales_orders_tenant_id_sales_order_id",
                table: "invoices",
                columns: new[] { "tenant_id", "sales_order_id" },
                principalTable: "sales_orders",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_locations_warehouses_tenant_id_warehouse_id",
                table: "locations",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lots_product_variants_tenant_id_variant_id",
                table: "lots",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_outbound_email_attachments_outbound_emails_tenant_id_outbou",
                table: "outbound_email_attachments",
                columns: new[] { "tenant_id", "outbound_email_id" },
                principalTable: "outbound_emails",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_outbound_email_documents_outbound_emails_tenant_id_outbound",
                table: "outbound_email_documents",
                columns: new[] { "tenant_id", "outbound_email_id" },
                principalTable: "outbound_emails",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_credit_notes_tenant_id_credit_note_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "credit_note_id" },
                principalTable: "credit_notes",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_invoices_tenant_id_invoice_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "invoice_id" },
                principalTable: "invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_payments_tenant_id_payment_id",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "payment_id" },
                principalTable: "payments",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_supplier_invoices_tenant_id_supplier_in",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "supplier_invoice_id" },
                principalTable: "supplier_invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payments_cash_sessions_tenant_id_cash_session_id",
                table: "payments",
                columns: new[] { "tenant_id", "cash_session_id" },
                principalTable: "cash_sessions",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payments_customers_tenant_id_customer_id",
                table: "payments",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payments_suppliers_tenant_id_supplier_id",
                table: "payments",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_price_list_items_price_lists_tenant_id_price_list_id",
                table: "price_list_items",
                columns: new[] { "tenant_id", "price_list_id" },
                principalTable: "price_lists",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_price_list_items_product_variants_tenant_id_variant_id",
                table: "price_list_items",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_product_variants_products_tenant_id_product_id",
                table: "product_variants",
                columns: new[] { "tenant_id", "product_id" },
                principalTable: "products",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_brands_tenant_id_brand_id",
                table: "products",
                columns: new[] { "tenant_id", "brand_id" },
                principalTable: "brands",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_categories_tenant_id_category_id",
                table: "products",
                columns: new[] { "tenant_id", "category_id" },
                principalTable: "categories",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_tax_rates_tenant_id_tax_rate_id",
                table: "products",
                columns: new[] { "tenant_id", "tax_rate_id" },
                principalTable: "tax_rates",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_units_tenant_id_unit_id",
                table: "products",
                columns: new[] { "tenant_id", "unit_id" },
                principalTable: "units",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_order_lines_product_variants_tenant_id_variant_id",
                table: "purchase_order_lines",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_order_lines_purchase_orders_tenant_id_purchase_ord",
                table: "purchase_order_lines",
                columns: new[] { "tenant_id", "purchase_order_id" },
                principalTable: "purchase_orders",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_orders_suppliers_tenant_id_supplier_id",
                table: "purchase_orders",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_orders_warehouses_tenant_id_warehouse_id",
                table: "purchase_orders",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_goods_receipt_lines_tenant_id_good",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "goods_receipt_line_id" },
                principalTable: "goods_receipt_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_goods_receipts_tenant_id_goods_rec",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "goods_receipt_id" },
                principalTable: "goods_receipts",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_product_variants_tenant_id_variant",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_supplier_credit_notes_tenant_id_su",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "supplier_credit_note_id" },
                principalTable: "supplier_credit_notes",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_supplier_invoices_tenant_id_suppli",
                table: "purchase_price_variances",
                columns: new[] { "tenant_id", "supplier_invoice_id" },
                principalTable: "supplier_invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_quote_line_product_variants_tenant_id_variant_id",
                table: "quote_line",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_quote_line_quotes_tenant_id_quote_id",
                table: "quote_line",
                columns: new[] { "tenant_id", "quote_id" },
                principalTable: "quotes",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_quotes_customers_tenant_id_customer_id",
                table: "quotes",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_role_permissions_roles_tenant_id_role_id",
                table: "role_permissions",
                columns: new[] { "tenant_id", "role_id" },
                principalTable: "roles",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_sales_order_lines_product_variants_tenant_id_variant_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_order_lines_quote_line_tenant_id_quote_line_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "quote_line_id" },
                principalTable: "quote_line",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_order_lines_sales_orders_tenant_id_sales_order_id",
                table: "sales_order_lines",
                columns: new[] { "tenant_id", "sales_order_id" },
                principalTable: "sales_orders",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_customers_tenant_id_customer_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_price_lists_tenant_id_price_list_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "price_list_id" },
                principalTable: "price_lists",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_quotes_tenant_id_quote_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "quote_id" },
                principalTable: "quotes",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_warehouses_tenant_id_warehouse_id",
                table: "sales_orders",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_serial_numbers_locations_tenant_id_location_id",
                table: "serial_numbers",
                columns: new[] { "tenant_id", "location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_serial_numbers_lots_tenant_id_lot_id",
                table: "serial_numbers",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_serial_numbers_product_variants_tenant_id_variant_id",
                table: "serial_numbers",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipment_delivery_notes_delivery_notes_tenant_id_delivery_n",
                table: "shipment_delivery_notes",
                columns: new[] { "tenant_id", "delivery_note_id" },
                principalTable: "delivery_notes",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipment_delivery_notes_shipments_tenant_id_shipment_id",
                table: "shipment_delivery_notes",
                columns: new[] { "tenant_id", "shipment_id" },
                principalTable: "shipments",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_shipment_events_shipments_tenant_id_shipment_id",
                table: "shipment_events",
                columns: new[] { "tenant_id", "shipment_id" },
                principalTable: "shipments",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_carriers_tenant_id_carrier_id",
                table: "shipments",
                columns: new[] { "tenant_id", "carrier_id" },
                principalTable: "carriers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_cod_remittances_tenant_id_cod_remittance_id",
                table: "shipments",
                columns: new[] { "tenant_id", "cod_remittance_id" },
                principalTable: "cod_remittances",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_customers_tenant_id_customer_id",
                table: "shipments",
                columns: new[] { "tenant_id", "customer_id" },
                principalTable: "customers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_file_objects_tenant_id_photo_file_id",
                table: "shipments",
                columns: new[] { "tenant_id", "photo_file_id" },
                principalTable: "file_objects",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_file_objects_tenant_id_signature_file_id",
                table: "shipments",
                columns: new[] { "tenant_id", "signature_file_id" },
                principalTable: "file_objects",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_users_tenant_id_driver_id",
                table: "shipments",
                columns: new[] { "tenant_id", "driver_id" },
                principalTable: "users",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustment_line_locations_tenant_id_location_id",
                table: "stock_adjustment_line",
                columns: new[] { "tenant_id", "location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustment_line_product_variants_tenant_id_variant_id",
                table: "stock_adjustment_line",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustment_line_stock_adjustments_tenant_id_adjustmen",
                table: "stock_adjustment_line",
                columns: new[] { "tenant_id", "adjustment_id" },
                principalTable: "stock_adjustments",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustments_warehouses_tenant_id_warehouse_id",
                table: "stock_adjustments",
                columns: new[] { "tenant_id", "warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_levels_locations_tenant_id_location_id",
                table: "stock_levels",
                columns: new[] { "tenant_id", "location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_levels_lots_tenant_id_lot_id",
                table: "stock_levels",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_levels_product_variants_tenant_id_variant_id",
                table: "stock_levels",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_locations_tenant_id_from_location_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "from_location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_locations_tenant_id_to_location_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "to_location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_lots_tenant_id_lot_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_product_variants_tenant_id_variant_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_serial_numbers_tenant_id_serial_number_id",
                table: "stock_movements",
                columns: new[] { "tenant_id", "serial_number_id" },
                principalTable: "serial_numbers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_reservations_stock_levels_tenant_id_stock_level_id",
                table: "stock_reservations",
                columns: new[] { "tenant_id", "stock_level_id" },
                principalTable: "stock_levels",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_locations_tenant_id_from_location_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "from_location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_locations_tenant_id_to_location_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "to_location_id" },
                principalTable: "locations",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_lots_tenant_id_lot_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "lot_id" },
                principalTable: "lots",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_product_variants_tenant_id_variant_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_stock_transfers_tenant_id_transfer_id",
                table: "stock_transfer_line",
                columns: new[] { "tenant_id", "transfer_id" },
                principalTable: "stock_transfers",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfers_warehouses_tenant_id_from_warehouse_id",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "from_warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfers_warehouses_tenant_id_to_warehouse_id",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "to_warehouse_id" },
                principalTable: "warehouses",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_allocations_supplier_credit_notes_tenant_id",
                table: "supplier_credit_allocations",
                columns: new[] { "tenant_id", "supplier_credit_note_id" },
                principalTable: "supplier_credit_notes",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_allocations_supplier_invoices_tenant_id_sup",
                table: "supplier_credit_allocations",
                columns: new[] { "tenant_id", "supplier_invoice_id" },
                principalTable: "supplier_invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_note_line_goods_receipt_lines_tenant_id_goo",
                table: "supplier_credit_note_line",
                columns: new[] { "tenant_id", "goods_receipt_line_id" },
                principalTable: "goods_receipt_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_note_line_product_variants_tenant_id_varian",
                table: "supplier_credit_note_line",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_note_line_supplier_credit_notes_tenant_id_s",
                table: "supplier_credit_note_line",
                columns: new[] { "tenant_id", "supplier_credit_note_id" },
                principalTable: "supplier_credit_notes",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_notes_supplier_invoices_tenant_id_supplier_",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "supplier_invoice_id" },
                principalTable: "supplier_invoices",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_notes_supplier_returns_tenant_id_supplier_r",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "supplier_return_id" },
                principalTable: "supplier_returns",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_notes_suppliers_tenant_id_supplier_id",
                table: "supplier_credit_notes",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoice_line_goods_receipt_lines_tenant_id_goods_r",
                table: "supplier_invoice_line",
                columns: new[] { "tenant_id", "goods_receipt_line_id" },
                principalTable: "goods_receipt_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoice_line_product_variants_tenant_id_variant_id",
                table: "supplier_invoice_line",
                columns: new[] { "tenant_id", "variant_id" },
                principalTable: "product_variants",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoice_line_supplier_invoices_tenant_id_supplier_",
                table: "supplier_invoice_line",
                columns: new[] { "tenant_id", "supplier_invoice_id" },
                principalTable: "supplier_invoices",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoices_suppliers_tenant_id_supplier_id",
                table: "supplier_invoices",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_return_line_goods_receipt_lines_tenant_id_goods_re",
                table: "supplier_return_line",
                columns: new[] { "tenant_id", "goods_receipt_line_id" },
                principalTable: "goods_receipt_lines",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_return_line_supplier_returns_tenant_id_supplier_re",
                table: "supplier_return_line",
                columns: new[] { "tenant_id", "supplier_return_id" },
                principalTable: "supplier_returns",
                principalColumns: new[] { "tenant_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_returns_goods_receipts_tenant_id_goods_receipt_id",
                table: "supplier_returns",
                columns: new[] { "tenant_id", "goods_receipt_id" },
                principalTable: "goods_receipts",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_returns_suppliers_tenant_id_supplier_id",
                table: "supplier_returns",
                columns: new[] { "tenant_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_suppliers_payment_terms_tenant_id_payment_term_id",
                table: "suppliers",
                columns: new[] { "tenant_id", "payment_term_id" },
                principalTable: "payment_terms",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_addresses_customers_tenant_id_customer_id",
                table: "addresses");

            migrationBuilder.DropForeignKey(
                name: "fk_addresses_suppliers_tenant_id_supplier_id",
                table: "addresses");

            migrationBuilder.DropForeignKey(
                name: "fk_barcodes_product_variants_tenant_id_variant_id",
                table: "barcodes");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_movements_cash_sessions_tenant_id_cash_session_id",
                table: "cash_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_movements_payments_tenant_id_payment_id",
                table: "cash_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_registers_warehouses_tenant_id_warehouse_id",
                table: "cash_registers");

            migrationBuilder.DropForeignKey(
                name: "fk_cash_sessions_cash_registers_tenant_id_cash_register_id",
                table: "cash_sessions");

            migrationBuilder.DropForeignKey(
                name: "fk_categories_categories_tenant_id_parent_id",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "fk_categories_file_objects_tenant_id_image_file_id",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittance_lines_cod_remittances_tenant_id_cod_remittan",
                table: "cod_remittance_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittance_lines_payments_tenant_id_payment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittance_lines_shipments_tenant_id_shipment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittances_carriers_tenant_id_carrier_id",
                table: "cod_remittances");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittances_cash_sessions_tenant_id_cash_session_id",
                table: "cod_remittances");

            migrationBuilder.DropForeignKey(
                name: "fk_cod_remittances_users_tenant_id_driver_id",
                table: "cod_remittances");

            migrationBuilder.DropForeignKey(
                name: "fk_contacts_customers_tenant_id_customer_id",
                table: "contacts");

            migrationBuilder.DropForeignKey(
                name: "fk_contacts_suppliers_tenant_id_supplier_id",
                table: "contacts");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_allocations_credit_notes_tenant_id_credit_note_",
                table: "credit_note_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_allocations_invoices_tenant_id_invoice_id",
                table: "credit_note_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_credit_notes_tenant_id_credit_note_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_invoice_lines_tenant_id_invoice_line_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_lots_tenant_id_lot_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_note_line_product_variants_tenant_id_variant_id",
                table: "credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_notes_customers_tenant_id_customer_id",
                table: "credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_notes_invoices_tenant_id_invoice_id",
                table: "credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_credit_notes_warehouses_tenant_id_warehouse_id",
                table: "credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_customer_type_price_lists_price_lists_tenant_id_price_list_",
                table: "customer_type_price_lists");

            migrationBuilder.DropForeignKey(
                name: "fk_customers_payment_terms_tenant_id_payment_term_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "fk_customers_price_lists_tenant_id_price_list_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_delivery_notes_tenant_id_delivery_note_",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_locations_tenant_id_location_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_lots_tenant_id_lot_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_product_variants_tenant_id_variant_id",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_note_lines_sales_order_lines_tenant_id_sales_order",
                table: "delivery_note_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_notes_customers_tenant_id_customer_id",
                table: "delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_notes_sales_orders_tenant_id_sales_order_id",
                table: "delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_notes_warehouses_tenant_id_warehouse_id",
                table: "delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_delivery_settings_product_variants_tenant_id_fee_variant_id",
                table: "delivery_settings");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_line_serials_goods_receipt_lines_tenant_id_go",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_line_serials_serial_numbers_tenant_id_serial_",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_file_objects_tenant_id_photo_file_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_goods_receipts_tenant_id_goods_receipt_",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_locations_tenant_id_location_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_lots_tenant_id_lot_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_product_variants_tenant_id_variant_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipt_lines_purchase_order_lines_tenant_id_purchase",
                table: "goods_receipt_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipts_purchase_orders_tenant_id_purchase_order_id",
                table: "goods_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipts_suppliers_tenant_id_supplier_id",
                table: "goods_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_goods_receipts_warehouses_tenant_id_warehouse_id",
                table: "goods_receipts");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_inventory_counts_tenant_id_count_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_locations_tenant_id_location_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_lots_tenant_id_lot_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_count_lines_product_variants_tenant_id_variant_id",
                table: "inventory_count_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_counts_warehouses_tenant_id_warehouse_id",
                table: "inventory_counts");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_delivery_note_lines_tenant_id_delivery_note_l",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_invoices_tenant_id_invoice_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_product_variants_tenant_id_variant_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_sales_order_lines_tenant_id_sales_order_line_",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoice_lines_shipments_tenant_id_shipment_id",
                table: "invoice_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_invoices_customers_tenant_id_customer_id",
                table: "invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_invoices_sales_orders_tenant_id_sales_order_id",
                table: "invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_locations_warehouses_tenant_id_warehouse_id",
                table: "locations");

            migrationBuilder.DropForeignKey(
                name: "fk_lots_product_variants_tenant_id_variant_id",
                table: "lots");

            migrationBuilder.DropForeignKey(
                name: "fk_outbound_email_attachments_outbound_emails_tenant_id_outbou",
                table: "outbound_email_attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_outbound_email_documents_outbound_emails_tenant_id_outbound",
                table: "outbound_email_documents");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_credit_notes_tenant_id_credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_invoices_tenant_id_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_payments_tenant_id_payment_id",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payment_allocations_supplier_invoices_tenant_id_supplier_in",
                table: "payment_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_payments_cash_sessions_tenant_id_cash_session_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "fk_payments_customers_tenant_id_customer_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "fk_payments_suppliers_tenant_id_supplier_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "fk_price_list_items_price_lists_tenant_id_price_list_id",
                table: "price_list_items");

            migrationBuilder.DropForeignKey(
                name: "fk_price_list_items_product_variants_tenant_id_variant_id",
                table: "price_list_items");

            migrationBuilder.DropForeignKey(
                name: "fk_product_variants_products_tenant_id_product_id",
                table: "product_variants");

            migrationBuilder.DropForeignKey(
                name: "fk_products_brands_tenant_id_brand_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_products_categories_tenant_id_category_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_products_tax_rates_tenant_id_tax_rate_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_products_units_tenant_id_unit_id",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_order_lines_product_variants_tenant_id_variant_id",
                table: "purchase_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_order_lines_purchase_orders_tenant_id_purchase_ord",
                table: "purchase_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_orders_suppliers_tenant_id_supplier_id",
                table: "purchase_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_orders_warehouses_tenant_id_warehouse_id",
                table: "purchase_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_goods_receipt_lines_tenant_id_good",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_goods_receipts_tenant_id_goods_rec",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_product_variants_tenant_id_variant",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_supplier_credit_notes_tenant_id_su",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_purchase_price_variances_supplier_invoices_tenant_id_suppli",
                table: "purchase_price_variances");

            migrationBuilder.DropForeignKey(
                name: "fk_quote_line_product_variants_tenant_id_variant_id",
                table: "quote_line");

            migrationBuilder.DropForeignKey(
                name: "fk_quote_line_quotes_tenant_id_quote_id",
                table: "quote_line");

            migrationBuilder.DropForeignKey(
                name: "fk_quotes_customers_tenant_id_customer_id",
                table: "quotes");

            migrationBuilder.DropForeignKey(
                name: "fk_role_permissions_roles_tenant_id_role_id",
                table: "role_permissions");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_order_lines_product_variants_tenant_id_variant_id",
                table: "sales_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_order_lines_quote_line_tenant_id_quote_line_id",
                table: "sales_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_order_lines_sales_orders_tenant_id_sales_order_id",
                table: "sales_order_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_customers_tenant_id_customer_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_price_lists_tenant_id_price_list_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_quotes_tenant_id_quote_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_sales_orders_warehouses_tenant_id_warehouse_id",
                table: "sales_orders");

            migrationBuilder.DropForeignKey(
                name: "fk_serial_numbers_locations_tenant_id_location_id",
                table: "serial_numbers");

            migrationBuilder.DropForeignKey(
                name: "fk_serial_numbers_lots_tenant_id_lot_id",
                table: "serial_numbers");

            migrationBuilder.DropForeignKey(
                name: "fk_serial_numbers_product_variants_tenant_id_variant_id",
                table: "serial_numbers");

            migrationBuilder.DropForeignKey(
                name: "fk_shipment_delivery_notes_delivery_notes_tenant_id_delivery_n",
                table: "shipment_delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_shipment_delivery_notes_shipments_tenant_id_shipment_id",
                table: "shipment_delivery_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_shipment_events_shipments_tenant_id_shipment_id",
                table: "shipment_events");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_carriers_tenant_id_carrier_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_cod_remittances_tenant_id_cod_remittance_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_customers_tenant_id_customer_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_file_objects_tenant_id_photo_file_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_file_objects_tenant_id_signature_file_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_shipments_users_tenant_id_driver_id",
                table: "shipments");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustment_line_locations_tenant_id_location_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustment_line_product_variants_tenant_id_variant_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustment_line_stock_adjustments_tenant_id_adjustmen",
                table: "stock_adjustment_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_adjustments_warehouses_tenant_id_warehouse_id",
                table: "stock_adjustments");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_levels_locations_tenant_id_location_id",
                table: "stock_levels");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_levels_lots_tenant_id_lot_id",
                table: "stock_levels");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_levels_product_variants_tenant_id_variant_id",
                table: "stock_levels");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_locations_tenant_id_from_location_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_locations_tenant_id_to_location_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_lots_tenant_id_lot_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_product_variants_tenant_id_variant_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_serial_numbers_tenant_id_serial_number_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_reservations_stock_levels_tenant_id_stock_level_id",
                table: "stock_reservations");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_locations_tenant_id_from_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_locations_tenant_id_to_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_lots_tenant_id_lot_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_product_variants_tenant_id_variant_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfer_line_stock_transfers_tenant_id_transfer_id",
                table: "stock_transfer_line");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfers_warehouses_tenant_id_from_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_transfers_warehouses_tenant_id_to_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_allocations_supplier_credit_notes_tenant_id",
                table: "supplier_credit_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_allocations_supplier_invoices_tenant_id_sup",
                table: "supplier_credit_allocations");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_note_line_goods_receipt_lines_tenant_id_goo",
                table: "supplier_credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_note_line_product_variants_tenant_id_varian",
                table: "supplier_credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_note_line_supplier_credit_notes_tenant_id_s",
                table: "supplier_credit_note_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_notes_supplier_invoices_tenant_id_supplier_",
                table: "supplier_credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_notes_supplier_returns_tenant_id_supplier_r",
                table: "supplier_credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_credit_notes_suppliers_tenant_id_supplier_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoice_line_goods_receipt_lines_tenant_id_goods_r",
                table: "supplier_invoice_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoice_line_product_variants_tenant_id_variant_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoice_line_supplier_invoices_tenant_id_supplier_",
                table: "supplier_invoice_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_invoices_suppliers_tenant_id_supplier_id",
                table: "supplier_invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_return_line_goods_receipt_lines_tenant_id_goods_re",
                table: "supplier_return_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_return_line_supplier_returns_tenant_id_supplier_re",
                table: "supplier_return_line");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_returns_goods_receipts_tenant_id_goods_receipt_id",
                table: "supplier_returns");

            migrationBuilder.DropForeignKey(
                name: "fk_supplier_returns_suppliers_tenant_id_supplier_id",
                table: "supplier_returns");

            migrationBuilder.DropForeignKey(
                name: "fk_suppliers_payment_terms_tenant_id_payment_term_id",
                table: "suppliers");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_warehouses_tenant_id_id",
                table: "warehouses");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_users_tenant_id_id",
                table: "users");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_units_tenant_id_id",
                table: "units");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_tax_rates_tenant_id_id",
                table: "tax_rates");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_suppliers_tenant_id_id",
                table: "suppliers");

            migrationBuilder.DropIndex(
                name: "ix_suppliers_tenant_id_payment_term_id",
                table: "suppliers");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_supplier_returns_tenant_id_id",
                table: "supplier_returns");

            migrationBuilder.DropIndex(
                name: "ix_supplier_returns_tenant_id_goods_receipt_id",
                table: "supplier_returns");

            migrationBuilder.DropIndex(
                name: "ix_supplier_returns_tenant_id_supplier_id",
                table: "supplier_returns");

            migrationBuilder.DropIndex(
                name: "ix_supplier_return_line_tenant_id_goods_receipt_line_id",
                table: "supplier_return_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_return_line_tenant_id_supplier_return_id",
                table: "supplier_return_line");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_supplier_invoices_tenant_id_id",
                table: "supplier_invoices");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoices_tenant_id_supplier_id",
                table: "supplier_invoices");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoice_line_tenant_id_goods_receipt_line_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoice_line_tenant_id_supplier_invoice_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_invoice_line_tenant_id_variant_id",
                table: "supplier_invoice_line");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_supplier_credit_notes_tenant_id_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_notes_tenant_id_supplier_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_notes_tenant_id_supplier_invoice_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_notes_tenant_id_supplier_return_id",
                table: "supplier_credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_note_line_tenant_id_goods_receipt_line_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_note_line_tenant_id_supplier_credit_note_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_note_line_tenant_id_variant_id",
                table: "supplier_credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_allocations_tenant_id_supplier_credit_note_",
                table: "supplier_credit_allocations");

            migrationBuilder.DropIndex(
                name: "ix_supplier_credit_allocations_tenant_id_supplier_invoice_id",
                table: "supplier_credit_allocations");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_stock_transfers_tenant_id_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfers_tenant_id_from_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfers_tenant_id_to_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_tenant_id_from_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_tenant_id_lot_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_tenant_id_to_location_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_tenant_id_transfer_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_transfer_line_tenant_id_variant_id",
                table: "stock_transfer_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_reservations_tenant_id_stock_level_id",
                table: "stock_reservations");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_tenant_id_from_location_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_tenant_id_serial_number_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_tenant_id_to_location_id",
                table: "stock_movements");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_stock_levels_tenant_id_id",
                table: "stock_levels");

            migrationBuilder.DropIndex(
                name: "ix_stock_levels_tenant_id_location_id",
                table: "stock_levels");

            migrationBuilder.DropIndex(
                name: "ix_stock_levels_tenant_id_lot_id",
                table: "stock_levels");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_stock_adjustments_tenant_id_id",
                table: "stock_adjustments");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustments_tenant_id_warehouse_id",
                table: "stock_adjustments");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustment_line_tenant_id_adjustment_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustment_line_tenant_id_location_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropIndex(
                name: "ix_stock_adjustment_line_tenant_id_variant_id",
                table: "stock_adjustment_line");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_shipments_tenant_id_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_tenant_id_carrier_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_tenant_id_cod_remittance_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_tenant_id_customer_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_tenant_id_photo_file_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipments_tenant_id_signature_file_id",
                table: "shipments");

            migrationBuilder.DropIndex(
                name: "ix_shipment_events_tenant_id_shipment_id",
                table: "shipment_events");

            migrationBuilder.DropIndex(
                name: "ix_shipment_delivery_notes_tenant_id_delivery_note_id",
                table: "shipment_delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_shipment_delivery_notes_tenant_id_shipment_id_delivery_note",
                table: "shipment_delivery_notes");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_serial_numbers_tenant_id_id",
                table: "serial_numbers");

            migrationBuilder.DropIndex(
                name: "ix_serial_numbers_tenant_id_location_id",
                table: "serial_numbers");

            migrationBuilder.DropIndex(
                name: "ix_serial_numbers_tenant_id_lot_id",
                table: "serial_numbers");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_sales_orders_tenant_id_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_tenant_id_customer_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_tenant_id_price_list_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_tenant_id_quote_id",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "ix_sales_orders_tenant_id_warehouse_id",
                table: "sales_orders");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_sales_order_lines_tenant_id_id",
                table: "sales_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_sales_order_lines_tenant_id_quote_line_id",
                table: "sales_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_sales_order_lines_tenant_id_sales_order_id",
                table: "sales_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_sales_order_lines_tenant_id_variant_id",
                table: "sales_order_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_roles_tenant_id_id",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_role_permissions_tenant_id_role_id",
                table: "role_permissions");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_quotes_tenant_id_id",
                table: "quotes");

            migrationBuilder.DropIndex(
                name: "ix_quotes_tenant_id_customer_id",
                table: "quotes");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_quote_line_tenant_id_id",
                table: "quote_line");

            migrationBuilder.DropIndex(
                name: "ix_quote_line_tenant_id_quote_id",
                table: "quote_line");

            migrationBuilder.DropIndex(
                name: "ix_quote_line_tenant_id_variant_id",
                table: "quote_line");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_tenant_id_goods_receipt_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_tenant_id_goods_receipt_line_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_tenant_id_supplier_credit_note_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_tenant_id_supplier_invoice_id",
                table: "purchase_price_variances");

            migrationBuilder.DropIndex(
                name: "ix_purchase_price_variances_tenant_id_variant_id",
                table: "purchase_price_variances");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_purchase_orders_tenant_id_id",
                table: "purchase_orders");

            migrationBuilder.DropIndex(
                name: "ix_purchase_orders_tenant_id_supplier_id",
                table: "purchase_orders");

            migrationBuilder.DropIndex(
                name: "ix_purchase_orders_tenant_id_warehouse_id",
                table: "purchase_orders");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_purchase_order_lines_tenant_id_id",
                table: "purchase_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_purchase_order_lines_tenant_id_purchase_order_id",
                table: "purchase_order_lines");

            migrationBuilder.DropIndex(
                name: "ix_purchase_order_lines_tenant_id_variant_id",
                table: "purchase_order_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_products_tenant_id_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_tenant_id_brand_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_tenant_id_category_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_tenant_id_tax_rate_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_products_tenant_id_unit_id",
                table: "products");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_product_variants_tenant_id_id",
                table: "product_variants");

            migrationBuilder.DropIndex(
                name: "ix_product_variants_tenant_id_product_id",
                table: "product_variants");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_price_lists_tenant_id_id",
                table: "price_lists");

            migrationBuilder.DropIndex(
                name: "ix_price_list_items_tenant_id_variant_id",
                table: "price_list_items");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_payments_tenant_id_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payments_tenant_id_cash_session_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payments_tenant_id_customer_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "ix_payments_tenant_id_supplier_id",
                table: "payments");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_payment_terms_tenant_id_id",
                table: "payment_terms");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_tenant_id_credit_note_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_tenant_id_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_tenant_id_payment_id",
                table: "payment_allocations");

            migrationBuilder.DropIndex(
                name: "ix_payment_allocations_tenant_id_supplier_invoice_id",
                table: "payment_allocations");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_outbound_emails_tenant_id_id",
                table: "outbound_emails");

            migrationBuilder.DropIndex(
                name: "ix_outbound_email_documents_tenant_id_outbound_email_id",
                table: "outbound_email_documents");

            migrationBuilder.DropIndex(
                name: "ix_outbound_email_attachments_tenant_id_outbound_email_id",
                table: "outbound_email_attachments");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_lots_tenant_id_id",
                table: "lots");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_locations_tenant_id_id",
                table: "locations");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_invoices_tenant_id_id",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_tenant_id_customer_id",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_tenant_id_sales_order_id",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_tenant_id_uuid",
                table: "invoices");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_invoice_lines_tenant_id_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_tenant_id_delivery_note_line_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_tenant_id_invoice_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_tenant_id_sales_order_line_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_tenant_id_shipment_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "ix_invoice_lines_tenant_id_variant_id",
                table: "invoice_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_inventory_counts_tenant_id_id",
                table: "inventory_counts");

            migrationBuilder.DropIndex(
                name: "ix_inventory_counts_tenant_id_warehouse_id",
                table: "inventory_counts");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_tenant_id_count_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_tenant_id_location_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_tenant_id_lot_id",
                table: "inventory_count_lines");

            migrationBuilder.DropIndex(
                name: "ix_inventory_count_lines_tenant_id_variant_id",
                table: "inventory_count_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_goods_receipts_tenant_id_id",
                table: "goods_receipts");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipts_tenant_id_purchase_order_id",
                table: "goods_receipts");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipts_tenant_id_supplier_id",
                table: "goods_receipts");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipts_tenant_id_warehouse_id",
                table: "goods_receipts");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_goods_receipt_lines_tenant_id_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_tenant_id_goods_receipt_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_tenant_id_location_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_tenant_id_lot_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_tenant_id_photo_file_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_tenant_id_purchase_order_line_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_lines_tenant_id_variant_id",
                table: "goods_receipt_lines");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_line_serials_tenant_id_goods_receipt_line_id",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropIndex(
                name: "ix_goods_receipt_line_serials_tenant_id_serial_number_id",
                table: "goods_receipt_line_serials");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_file_objects_tenant_id_id",
                table: "file_objects");

            migrationBuilder.DropIndex(
                name: "ix_delivery_settings_tenant_id_fee_variant_id",
                table: "delivery_settings");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_delivery_notes_tenant_id_id",
                table: "delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_delivery_notes_tenant_id_customer_id",
                table: "delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_delivery_notes_tenant_id_sales_order_id",
                table: "delivery_notes");

            migrationBuilder.DropIndex(
                name: "ix_delivery_notes_tenant_id_warehouse_id",
                table: "delivery_notes");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_delivery_note_lines_tenant_id_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_tenant_id_delivery_note_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_tenant_id_location_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_tenant_id_lot_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_tenant_id_sales_order_line_id",
                table: "delivery_note_lines");

            migrationBuilder.DropIndex(
                name: "ix_delivery_note_lines_tenant_id_variant_id",
                table: "delivery_note_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_customers_tenant_id_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_customers_tenant_id_payment_term_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_customers_tenant_id_price_list_id",
                table: "customers");

            migrationBuilder.DropIndex(
                name: "ix_customer_type_price_lists_tenant_id_price_list_id",
                table: "customer_type_price_lists");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_credit_notes_tenant_id_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_notes_tenant_id_customer_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_notes_tenant_id_invoice_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_notes_tenant_id_warehouse_id",
                table: "credit_notes");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_tenant_id_credit_note_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_tenant_id_invoice_line_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_tenant_id_lot_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_line_tenant_id_variant_id",
                table: "credit_note_line");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_allocations_tenant_id_credit_note_id",
                table: "credit_note_allocations");

            migrationBuilder.DropIndex(
                name: "ix_credit_note_allocations_tenant_id_invoice_id",
                table: "credit_note_allocations");

            migrationBuilder.DropIndex(
                name: "ix_contacts_tenant_id_customer_id",
                table: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_contacts_tenant_id_supplier_id",
                table: "contacts");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_cod_remittances_tenant_id_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittances_tenant_id_carrier_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittances_tenant_id_cash_session_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittances_tenant_id_driver_id",
                table: "cod_remittances");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittance_lines_tenant_id_cod_remittance_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittance_lines_tenant_id_payment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropIndex(
                name: "ix_cod_remittance_lines_tenant_id_shipment_id",
                table: "cod_remittance_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_categories_tenant_id_id",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "ix_categories_tenant_id_image_file_id",
                table: "categories");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_cash_sessions_tenant_id_id",
                table: "cash_sessions");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_cash_registers_tenant_id_id",
                table: "cash_registers");

            migrationBuilder.DropIndex(
                name: "ix_cash_registers_tenant_id_warehouse_id",
                table: "cash_registers");

            migrationBuilder.DropIndex(
                name: "ix_cash_movements_tenant_id_cash_session_id",
                table: "cash_movements");

            migrationBuilder.DropIndex(
                name: "ix_cash_movements_tenant_id_payment_id",
                table: "cash_movements");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_carriers_tenant_id_id",
                table: "carriers");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_brands_tenant_id_id",
                table: "brands");

            migrationBuilder.DropIndex(
                name: "ix_barcodes_tenant_id_variant_id",
                table: "barcodes");

            migrationBuilder.DropIndex(
                name: "ix_addresses_tenant_id_customer_id",
                table: "addresses");

            migrationBuilder.DropIndex(
                name: "ix_addresses_tenant_id_supplier_id",
                table: "addresses");

            migrationBuilder.CreateIndex(
                name: "ix_suppliers_payment_term_id",
                table: "suppliers",
                column: "payment_term_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_returns_goods_receipt_id",
                table: "supplier_returns",
                column: "goods_receipt_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_returns_supplier_id",
                table: "supplier_returns",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_return_line_goods_receipt_line_id",
                table: "supplier_return_line",
                column: "goods_receipt_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_return_line_supplier_return_id",
                table: "supplier_return_line",
                column: "supplier_return_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoices_supplier_id",
                table: "supplier_invoices",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_line_goods_receipt_line_id",
                table: "supplier_invoice_line",
                column: "goods_receipt_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_line_supplier_invoice_id",
                table: "supplier_invoice_line",
                column: "supplier_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_line_variant_id",
                table: "supplier_invoice_line",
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
                name: "ix_supplier_credit_note_line_goods_receipt_line_id",
                table: "supplier_credit_note_line",
                column: "goods_receipt_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_supplier_credit_note_id",
                table: "supplier_credit_note_line",
                column: "supplier_credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_credit_note_line_variant_id",
                table: "supplier_credit_note_line",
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
                name: "ix_stock_transfers_from_warehouse_id",
                table: "stock_transfers",
                column: "from_warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfers_to_warehouse_id",
                table: "stock_transfers",
                column: "to_warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_from_location_id",
                table: "stock_transfer_line",
                column: "from_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_lot_id",
                table: "stock_transfer_line",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_to_location_id",
                table: "stock_transfer_line",
                column: "to_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_transfer_id",
                table: "stock_transfer_line",
                column: "transfer_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_transfer_line_variant_id",
                table: "stock_transfer_line",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_reservations_stock_level_id",
                table: "stock_reservations",
                column: "stock_level_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_from_location_id",
                table: "stock_movements",
                column: "from_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_lot_id",
                table: "stock_movements",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_serial_number_id",
                table: "stock_movements",
                column: "serial_number_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_to_location_id",
                table: "stock_movements",
                column: "to_location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_variant_id",
                table: "stock_movements",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_levels_location_id",
                table: "stock_levels",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_levels_lot_id",
                table: "stock_levels",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_levels_variant_id",
                table: "stock_levels",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustments_warehouse_id",
                table: "stock_adjustments",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustment_line_adjustment_id",
                table: "stock_adjustment_line",
                column: "adjustment_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustment_line_location_id",
                table: "stock_adjustment_line",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_adjustment_line_variant_id",
                table: "stock_adjustment_line",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipments_carrier_id",
                table: "shipments",
                column: "carrier_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipments_cod_remittance_id",
                table: "shipments",
                column: "cod_remittance_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipments_customer_id",
                table: "shipments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipments_driver_id",
                table: "shipments",
                column: "driver_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipments_photo_file_id",
                table: "shipments",
                column: "photo_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipments_signature_file_id",
                table: "shipments",
                column: "signature_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_shipment_delivery_notes_shipment_id_delivery_note_id",
                table: "shipment_delivery_notes",
                columns: new[] { "shipment_id", "delivery_note_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_serial_numbers_location_id",
                table: "serial_numbers",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "ix_serial_numbers_lot_id",
                table: "serial_numbers",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_serial_numbers_variant_id",
                table: "serial_numbers",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_customer_id",
                table: "sales_orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_price_list_id",
                table: "sales_orders",
                column: "price_list_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_quote_id",
                table: "sales_orders",
                column: "quote_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_orders_warehouse_id",
                table: "sales_orders",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_order_lines_quote_line_id",
                table: "sales_order_lines",
                column: "quote_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_order_lines_sales_order_id",
                table: "sales_order_lines",
                column: "sales_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_order_lines_variant_id",
                table: "sales_order_lines",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_quotes_customer_id",
                table: "quotes",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_quote_line_quote_id",
                table: "quote_line",
                column: "quote_id");

            migrationBuilder.CreateIndex(
                name: "ix_quote_line_variant_id",
                table: "quote_line",
                column: "variant_id");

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
                name: "ix_purchase_price_variances_variant_id",
                table: "purchase_price_variances",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_supplier_id",
                table: "purchase_orders",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_warehouse_id",
                table: "purchase_orders",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_lines_purchase_order_id",
                table: "purchase_order_lines",
                column: "purchase_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_lines_variant_id",
                table: "purchase_order_lines",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_brand_id",
                table: "products",
                column: "brand_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_category_id",
                table: "products",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_tax_rate_id",
                table: "products",
                column: "tax_rate_id");

            migrationBuilder.CreateIndex(
                name: "ix_products_unit_id",
                table: "products",
                column: "unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_variants_product_id",
                table: "product_variants",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_price_list_items_price_list_id",
                table: "price_list_items",
                column: "price_list_id");

            migrationBuilder.CreateIndex(
                name: "ix_price_list_items_variant_id",
                table: "price_list_items",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_cash_session_id",
                table: "payments",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_customer_id",
                table: "payments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_supplier_id",
                table: "payments",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_credit_note_id",
                table: "payment_allocations",
                column: "credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_invoice_id",
                table: "payment_allocations",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_payment_id",
                table: "payment_allocations",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_supplier_invoice_id",
                table: "payment_allocations",
                column: "supplier_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_outbound_email_documents_outbound_email_id",
                table: "outbound_email_documents",
                column: "outbound_email_id");

            migrationBuilder.CreateIndex(
                name: "ix_outbound_email_attachments_outbound_email_id",
                table: "outbound_email_attachments",
                column: "outbound_email_id");

            migrationBuilder.CreateIndex(
                name: "ix_lots_variant_id",
                table: "lots",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_locations_warehouse_id",
                table: "locations",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_customer_id",
                table: "invoices",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_sales_order_id",
                table: "invoices",
                column: "sales_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_uuid",
                table: "invoices",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_delivery_note_line_id",
                table: "invoice_lines",
                column: "delivery_note_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_invoice_id",
                table: "invoice_lines",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_sales_order_line_id",
                table: "invoice_lines",
                column: "sales_order_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_shipment_id",
                table: "invoice_lines",
                column: "shipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_variant_id",
                table: "invoice_lines",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_counts_warehouse_id",
                table: "inventory_counts",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_count_id",
                table: "inventory_count_lines",
                column: "count_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_location_id",
                table: "inventory_count_lines",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_lot_id",
                table: "inventory_count_lines",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_count_lines_variant_id",
                table: "inventory_count_lines",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipts_purchase_order_id",
                table: "goods_receipts",
                column: "purchase_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipts_supplier_id",
                table: "goods_receipts",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipts_warehouse_id",
                table: "goods_receipts",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_goods_receipt_id",
                table: "goods_receipt_lines",
                column: "goods_receipt_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_location_id",
                table: "goods_receipt_lines",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_lot_id",
                table: "goods_receipt_lines",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_photo_file_id",
                table: "goods_receipt_lines",
                column: "photo_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_purchase_order_line_id",
                table: "goods_receipt_lines",
                column: "purchase_order_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_lines_variant_id",
                table: "goods_receipt_lines",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_goods_receipt_line_serials_serial_number_id",
                table: "goods_receipt_line_serials",
                column: "serial_number_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_settings_fee_variant_id",
                table: "delivery_settings",
                column: "fee_variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_notes_customer_id",
                table: "delivery_notes",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_notes_sales_order_id",
                table: "delivery_notes",
                column: "sales_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_notes_warehouse_id",
                table: "delivery_notes",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_delivery_note_id",
                table: "delivery_note_lines",
                column: "delivery_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_location_id",
                table: "delivery_note_lines",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_lot_id",
                table: "delivery_note_lines",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_sales_order_line_id",
                table: "delivery_note_lines",
                column: "sales_order_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_delivery_note_lines_variant_id",
                table: "delivery_note_lines",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_customers_payment_term_id",
                table: "customers",
                column: "payment_term_id");

            migrationBuilder.CreateIndex(
                name: "ix_customers_price_list_id",
                table: "customers",
                column: "price_list_id");

            migrationBuilder.CreateIndex(
                name: "ix_customer_type_price_lists_price_list_id",
                table: "customer_type_price_lists",
                column: "price_list_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_customer_id",
                table: "credit_notes",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_invoice_id",
                table: "credit_notes",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_warehouse_id",
                table: "credit_notes",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_credit_note_id",
                table: "credit_note_line",
                column: "credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_invoice_line_id",
                table: "credit_note_line",
                column: "invoice_line_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_lot_id",
                table: "credit_note_line",
                column: "lot_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_line_variant_id",
                table: "credit_note_line",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_credit_note_id",
                table: "credit_note_allocations",
                column: "credit_note_id");

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_invoice_id",
                table: "credit_note_allocations",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_contacts_customer_id",
                table: "contacts",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_contacts_supplier_id",
                table: "contacts",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittances_carrier_id",
                table: "cod_remittances",
                column: "carrier_id");

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittances_cash_session_id",
                table: "cod_remittances",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittances_driver_id",
                table: "cod_remittances",
                column: "driver_id");

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittance_lines_cod_remittance_id",
                table: "cod_remittance_lines",
                column: "cod_remittance_id");

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittance_lines_payment_id",
                table: "cod_remittance_lines",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_cod_remittance_lines_shipment_id",
                table: "cod_remittance_lines",
                column: "shipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_categories_image_file_id",
                table: "categories",
                column: "image_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_categories_parent_id",
                table: "categories",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_sessions_cash_register_id",
                table: "cash_sessions",
                column: "cash_register_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_registers_warehouse_id",
                table: "cash_registers",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_movements_cash_session_id",
                table: "cash_movements",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_movements_payment_id",
                table: "cash_movements",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_barcodes_variant_id",
                table: "barcodes",
                column: "variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_addresses_customer_id",
                table: "addresses",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_addresses_supplier_id",
                table: "addresses",
                column: "supplier_id");

            migrationBuilder.AddForeignKey(
                name: "fk_addresses_customers_customer_id",
                table: "addresses",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_addresses_suppliers_supplier_id",
                table: "addresses",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_barcodes_product_variants_variant_id",
                table: "barcodes",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_cash_movements_cash_sessions_cash_session_id",
                table: "cash_movements",
                column: "cash_session_id",
                principalTable: "cash_sessions",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_cash_movements_payments_payment_id",
                table: "cash_movements",
                column: "payment_id",
                principalTable: "payments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cash_registers_warehouses_warehouse_id",
                table: "cash_registers",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cash_sessions_cash_registers_cash_register_id",
                table: "cash_sessions",
                column: "cash_register_id",
                principalTable: "cash_registers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_categories_categories_parent_id",
                table: "categories",
                column: "parent_id",
                principalTable: "categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_categories_files_image_file_id",
                table: "categories",
                column: "image_file_id",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittance_lines_cod_remittances_cod_remittance_id",
                table: "cod_remittance_lines",
                column: "cod_remittance_id",
                principalTable: "cod_remittances",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittance_lines_payments_payment_id",
                table: "cod_remittance_lines",
                column: "payment_id",
                principalTable: "payments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittance_lines_shipments_shipment_id",
                table: "cod_remittance_lines",
                column: "shipment_id",
                principalTable: "shipments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittances_asp_net_users_driver_id",
                table: "cod_remittances",
                column: "driver_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittances_carriers_carrier_id",
                table: "cod_remittances",
                column: "carrier_id",
                principalTable: "carriers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cod_remittances_cash_sessions_cash_session_id",
                table: "cod_remittances",
                column: "cash_session_id",
                principalTable: "cash_sessions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contacts_customers_customer_id",
                table: "contacts",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_contacts_suppliers_supplier_id",
                table: "contacts",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_allocations_credit_notes_credit_note_id",
                table: "credit_note_allocations",
                column: "credit_note_id",
                principalTable: "credit_notes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_allocations_invoices_invoice_id",
                table: "credit_note_allocations",
                column: "invoice_id",
                principalTable: "invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_credit_notes_credit_note_id",
                table: "credit_note_line",
                column: "credit_note_id",
                principalTable: "credit_notes",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_invoice_lines_invoice_line_id",
                table: "credit_note_line",
                column: "invoice_line_id",
                principalTable: "invoice_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_lots_lot_id",
                table: "credit_note_line",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_note_line_variants_variant_id",
                table: "credit_note_line",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_notes_customers_customer_id",
                table: "credit_notes",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_notes_invoices_invoice_id",
                table: "credit_notes",
                column: "invoice_id",
                principalTable: "invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_credit_notes_warehouses_warehouse_id",
                table: "credit_notes",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customer_type_price_lists_price_lists_price_list_id",
                table: "customer_type_price_lists",
                column: "price_list_id",
                principalTable: "price_lists",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customers_payment_terms_payment_term_id",
                table: "customers",
                column: "payment_term_id",
                principalTable: "payment_terms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_customers_price_lists_price_list_id",
                table: "customers",
                column: "price_list_id",
                principalTable: "price_lists",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_delivery_notes_delivery_note_id",
                table: "delivery_note_lines",
                column: "delivery_note_id",
                principalTable: "delivery_notes",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_locations_location_id",
                table: "delivery_note_lines",
                column: "location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_lots_lot_id",
                table: "delivery_note_lines",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_sales_order_lines_sales_order_line_id",
                table: "delivery_note_lines",
                column: "sales_order_line_id",
                principalTable: "sales_order_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_note_lines_variants_variant_id",
                table: "delivery_note_lines",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_notes_customers_customer_id",
                table: "delivery_notes",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_notes_sales_orders_sales_order_id",
                table: "delivery_notes",
                column: "sales_order_id",
                principalTable: "sales_orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_notes_warehouses_warehouse_id",
                table: "delivery_notes",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_delivery_settings_variants_fee_variant_id",
                table: "delivery_settings",
                column: "fee_variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_line_serials_goods_receipt_lines_goods_receip",
                table: "goods_receipt_line_serials",
                column: "goods_receipt_line_id",
                principalTable: "goods_receipt_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_line_serials_serial_numbers_serial_number_id",
                table: "goods_receipt_line_serials",
                column: "serial_number_id",
                principalTable: "serial_numbers",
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
                name: "fk_goods_receipt_lines_goods_receipts_goods_receipt_id",
                table: "goods_receipt_lines",
                column: "goods_receipt_id",
                principalTable: "goods_receipts",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_locations_location_id",
                table: "goods_receipt_lines",
                column: "location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_lots_lot_id",
                table: "goods_receipt_lines",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_purchase_order_lines_purchase_order_lin",
                table: "goods_receipt_lines",
                column: "purchase_order_line_id",
                principalTable: "purchase_order_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipt_lines_variants_variant_id",
                table: "goods_receipt_lines",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipts_purchase_orders_purchase_order_id",
                table: "goods_receipts",
                column: "purchase_order_id",
                principalTable: "purchase_orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipts_suppliers_supplier_id",
                table: "goods_receipts",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goods_receipts_warehouses_warehouse_id",
                table: "goods_receipts",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_inventory_counts_count_id",
                table: "inventory_count_lines",
                column: "count_id",
                principalTable: "inventory_counts",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_locations_location_id",
                table: "inventory_count_lines",
                column: "location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_lots_lot_id",
                table: "inventory_count_lines",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_count_lines_variants_variant_id",
                table: "inventory_count_lines",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_counts_warehouses_warehouse_id",
                table: "inventory_counts",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_delivery_note_lines_delivery_note_line_id",
                table: "invoice_lines",
                column: "delivery_note_line_id",
                principalTable: "delivery_note_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_invoices_invoice_id",
                table: "invoice_lines",
                column: "invoice_id",
                principalTable: "invoices",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_sales_order_lines_sales_order_line_id",
                table: "invoice_lines",
                column: "sales_order_line_id",
                principalTable: "sales_order_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_shipments_shipment_id",
                table: "invoice_lines",
                column: "shipment_id",
                principalTable: "shipments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoice_lines_variants_variant_id",
                table: "invoice_lines",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoices_customers_customer_id",
                table: "invoices",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoices_sales_orders_sales_order_id",
                table: "invoices",
                column: "sales_order_id",
                principalTable: "sales_orders",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_locations_warehouses_warehouse_id",
                table: "locations",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_lots_variants_variant_id",
                table: "lots",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_outbound_email_attachments_outbound_emails_outbound_email_id",
                table: "outbound_email_attachments",
                column: "outbound_email_id",
                principalTable: "outbound_emails",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_outbound_email_documents_outbound_emails_outbound_email_id",
                table: "outbound_email_documents",
                column: "outbound_email_id",
                principalTable: "outbound_emails",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_credit_notes_credit_note_id",
                table: "payment_allocations",
                column: "credit_note_id",
                principalTable: "credit_notes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_invoices_invoice_id",
                table: "payment_allocations",
                column: "invoice_id",
                principalTable: "invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_payments_payment_id",
                table: "payment_allocations",
                column: "payment_id",
                principalTable: "payments",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_payment_allocations_supplier_invoices_supplier_invoice_id",
                table: "payment_allocations",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payments_cash_sessions_cash_session_id",
                table: "payments",
                column: "cash_session_id",
                principalTable: "cash_sessions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payments_customers_customer_id",
                table: "payments",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_payments_suppliers_supplier_id",
                table: "payments",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_price_list_items_price_lists_price_list_id",
                table: "price_list_items",
                column: "price_list_id",
                principalTable: "price_lists",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_price_list_items_variants_variant_id",
                table: "price_list_items",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_product_variants_products_product_id",
                table: "product_variants",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_brands_brand_id",
                table: "products",
                column: "brand_id",
                principalTable: "brands",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_categories_category_id",
                table: "products",
                column: "category_id",
                principalTable: "categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_tax_rates_tax_rate_id",
                table: "products",
                column: "tax_rate_id",
                principalTable: "tax_rates",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_products_units_unit_id",
                table: "products",
                column: "unit_id",
                principalTable: "units",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_order_lines_purchase_orders_purchase_order_id",
                table: "purchase_order_lines",
                column: "purchase_order_id",
                principalTable: "purchase_orders",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_order_lines_variants_variant_id",
                table: "purchase_order_lines",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_orders_suppliers_supplier_id",
                table: "purchase_orders",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_orders_warehouses_warehouse_id",
                table: "purchase_orders",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_goods_receipt_lines_goods_receipt_",
                table: "purchase_price_variances",
                column: "goods_receipt_line_id",
                principalTable: "goods_receipt_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_goods_receipts_goods_receipt_id",
                table: "purchase_price_variances",
                column: "goods_receipt_id",
                principalTable: "goods_receipts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_supplier_credit_notes_supplier_cre",
                table: "purchase_price_variances",
                column: "supplier_credit_note_id",
                principalTable: "supplier_credit_notes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_supplier_invoices_supplier_invoice",
                table: "purchase_price_variances",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_purchase_price_variances_variants_variant_id",
                table: "purchase_price_variances",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_quote_line_quotes_quote_id",
                table: "quote_line",
                column: "quote_id",
                principalTable: "quotes",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_quote_line_variants_variant_id",
                table: "quote_line",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_quotes_customers_customer_id",
                table: "quotes",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_role_permissions_roles_role_id",
                table: "role_permissions",
                column: "role_id",
                principalTable: "roles",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_sales_order_lines_quote_line_quote_line_id",
                table: "sales_order_lines",
                column: "quote_line_id",
                principalTable: "quote_line",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_order_lines_sales_orders_sales_order_id",
                table: "sales_order_lines",
                column: "sales_order_id",
                principalTable: "sales_orders",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_sales_order_lines_variants_variant_id",
                table: "sales_order_lines",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_customers_customer_id",
                table: "sales_orders",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_price_lists_price_list_id",
                table: "sales_orders",
                column: "price_list_id",
                principalTable: "price_lists",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_quotes_quote_id",
                table: "sales_orders",
                column: "quote_id",
                principalTable: "quotes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sales_orders_warehouses_warehouse_id",
                table: "sales_orders",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_serial_numbers_locations_location_id",
                table: "serial_numbers",
                column: "location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_serial_numbers_lots_lot_id",
                table: "serial_numbers",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_serial_numbers_variants_variant_id",
                table: "serial_numbers",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipment_delivery_notes_delivery_notes_delivery_note_id",
                table: "shipment_delivery_notes",
                column: "delivery_note_id",
                principalTable: "delivery_notes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipment_delivery_notes_shipments_shipment_id",
                table: "shipment_delivery_notes",
                column: "shipment_id",
                principalTable: "shipments",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_shipment_events_shipments_shipment_id",
                table: "shipment_events",
                column: "shipment_id",
                principalTable: "shipments",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_asp_net_users_driver_id",
                table: "shipments",
                column: "driver_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_carriers_carrier_id",
                table: "shipments",
                column: "carrier_id",
                principalTable: "carriers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_cod_remittances_cod_remittance_id",
                table: "shipments",
                column: "cod_remittance_id",
                principalTable: "cod_remittances",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_shipments_customers_customer_id",
                table: "shipments",
                column: "customer_id",
                principalTable: "customers",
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

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustment_line_locations_location_id",
                table: "stock_adjustment_line",
                column: "location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustment_line_stock_adjustments_adjustment_id",
                table: "stock_adjustment_line",
                column: "adjustment_id",
                principalTable: "stock_adjustments",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustment_line_variants_variant_id",
                table: "stock_adjustment_line",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_adjustments_warehouses_warehouse_id",
                table: "stock_adjustments",
                column: "warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_levels_locations_location_id",
                table: "stock_levels",
                column: "location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_levels_lots_lot_id",
                table: "stock_levels",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_levels_variants_variant_id",
                table: "stock_levels",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_locations_from_location_id",
                table: "stock_movements",
                column: "from_location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_locations_to_location_id",
                table: "stock_movements",
                column: "to_location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_lots_lot_id",
                table: "stock_movements",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_serial_numbers_serial_number_id",
                table: "stock_movements",
                column: "serial_number_id",
                principalTable: "serial_numbers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_variants_variant_id",
                table: "stock_movements",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_reservations_stock_levels_stock_level_id",
                table: "stock_reservations",
                column: "stock_level_id",
                principalTable: "stock_levels",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_locations_from_location_id",
                table: "stock_transfer_line",
                column: "from_location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_locations_to_location_id",
                table: "stock_transfer_line",
                column: "to_location_id",
                principalTable: "locations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_lots_lot_id",
                table: "stock_transfer_line",
                column: "lot_id",
                principalTable: "lots",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_stock_transfers_transfer_id",
                table: "stock_transfer_line",
                column: "transfer_id",
                principalTable: "stock_transfers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfer_line_variants_variant_id",
                table: "stock_transfer_line",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfers_warehouses_from_warehouse_id",
                table: "stock_transfers",
                column: "from_warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_transfers_warehouses_to_warehouse_id",
                table: "stock_transfers",
                column: "to_warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_allocations_supplier_credit_notes_supplier_",
                table: "supplier_credit_allocations",
                column: "supplier_credit_note_id",
                principalTable: "supplier_credit_notes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_allocations_supplier_invoices_supplier_invo",
                table: "supplier_credit_allocations",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_note_line_goods_receipt_lines_goods_receipt",
                table: "supplier_credit_note_line",
                column: "goods_receipt_line_id",
                principalTable: "goods_receipt_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_note_line_supplier_credit_notes_supplier_cr",
                table: "supplier_credit_note_line",
                column: "supplier_credit_note_id",
                principalTable: "supplier_credit_notes",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_note_line_variants_variant_id",
                table: "supplier_credit_note_line",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_notes_supplier_invoices_supplier_invoice_id",
                table: "supplier_credit_notes",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_notes_supplier_returns_supplier_return_id",
                table: "supplier_credit_notes",
                column: "supplier_return_id",
                principalTable: "supplier_returns",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_credit_notes_suppliers_supplier_id",
                table: "supplier_credit_notes",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoice_line_goods_receipt_lines_goods_receipt_lin",
                table: "supplier_invoice_line",
                column: "goods_receipt_line_id",
                principalTable: "goods_receipt_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoice_line_supplier_invoices_supplier_invoice_id",
                table: "supplier_invoice_line",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoice_line_variants_variant_id",
                table: "supplier_invoice_line",
                column: "variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_invoices_suppliers_supplier_id",
                table: "supplier_invoices",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_return_line_goods_receipt_lines_goods_receipt_line",
                table: "supplier_return_line",
                column: "goods_receipt_line_id",
                principalTable: "goods_receipt_lines",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_return_line_supplier_returns_supplier_return_id",
                table: "supplier_return_line",
                column: "supplier_return_id",
                principalTable: "supplier_returns",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_returns_goods_receipts_goods_receipt_id",
                table: "supplier_returns",
                column: "goods_receipt_id",
                principalTable: "goods_receipts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_supplier_returns_suppliers_supplier_id",
                table: "supplier_returns",
                column: "supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_suppliers_payment_terms_payment_term_id",
                table: "suppliers",
                column: "payment_term_id",
                principalTable: "payment_terms",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
