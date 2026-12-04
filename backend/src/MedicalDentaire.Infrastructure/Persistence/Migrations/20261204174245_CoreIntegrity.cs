using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedicalDentaire.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// TEST-02 (D148): validated documents, closed cash sessions and payments are frozen in the database too, like the
    /// stock and activity journals. Once a row reaches a final status its amounts, quantities and links cannot be
    /// updated and it cannot be deleted; its lines cannot be added, removed or changed. Only the columns listed are
    /// frozen, so what legitimately moves after validation (payment status, paid / credited / invoiced / returned
    /// quantities and amounts, cancellation, a counter ticket turned into an invoice, archive fields) still goes through.
    /// Tenant purges disable the triggers inside their own transaction.
    /// </summary>
    public partial class CoreIntegrity : Migration
    {
        /// <summary>Header tables: frozen statuses ("*" = always), frozen columns, statuses a frozen row may never go back to.</summary>
        internal static readonly (string Table, string Statuses, string Columns, string NeverBack)[] Documents =
        [
        ("invoices", "Issued,PartiallyPaid,Paid,Cancelled", "total_ht,total_tax,total_ttc,uuid", "Draft"),
        ("credit_notes", "Issued,Cancelled", "invoice_id,total_ht,total_tax,total_ttc,restock", "Draft"),
        ("supplier_invoices", "Validated,PartiallyPaid,Paid,Cancelled", "supplier_id,total_ht,total_tax,total_ttc", "Draft"),
        ("supplier_credit_notes", "Validated,Cancelled", "supplier_id,type,supplier_invoice_id,total_ht,total_tax,total_ttc", "Draft"),
        ("goods_receipts", "Validated,Cancelled", "supplier_id,warehouse_id,purchase_order_id", "Draft"),
        ("delivery_notes", "Validated,Returned", "warehouse_id,sales_order_id", "Draft"),
        ("stock_adjustments", "Validated", "warehouse_id", "Draft"),
        ("stock_transfers", "Validated", "from_warehouse_id,to_warehouse_id", "Draft"),
        ("inventory_counts", "Validated", "warehouse_id", "Open"),
        ("cash_sessions", "Closed", "cash_register_id,opening_float,expected_amount,counted_amount,difference,closed_at,status", ""),
        ("payments", "*", "direction,method,amount,payment_date,supplier_id", ""),
        ];

        /// <summary>Line tables: foreign key to the header, header table, header statuses that freeze the lines, frozen columns.</summary>
        internal static readonly (string Table, string ForeignKey, string Parent, string Statuses, string Columns)[] Lines =
        [
        ("invoice_lines", "invoice_id", "invoices", "Issued,PartiallyPaid,Paid,Cancelled", "variant_id,quantity,unit_price_ht,discount_percent,tax_rate,total_ht,total_tax,total_ttc"),
        ("credit_note_line", "credit_note_id", "credit_notes", "Issued,Cancelled", "invoice_line_id,variant_id,quantity,unit_price_ht,discount_percent,tax_rate,total_ht,total_tax,total_ttc,lot_id"),
        ("supplier_invoice_line", "supplier_invoice_id", "supplier_invoices", "Validated,PartiallyPaid,Paid,Cancelled", "variant_id,quantity,unit_price_ht,discount_percent,tax_rate,total_ht,total_tax,total_ttc,goods_receipt_line_id"),
        ("supplier_credit_note_line", "supplier_credit_note_id", "supplier_credit_notes", "Validated,Cancelled", "variant_id,quantity,unit_price_ht,discount_percent,tax_rate,total_ht,total_tax,total_ttc,goods_receipt_line_id"),
        ("goods_receipt_lines", "goods_receipt_id", "goods_receipts", "Validated,Cancelled", "variant_id,purchase_order_line_id,received_quantity,rejected_quantity,lot_number,location_id"),
        ("delivery_note_lines", "delivery_note_id", "delivery_notes", "Validated,Returned", "variant_id,sales_order_line_id,quantity,lot_id,location_id"),
        ("stock_adjustment_line", "adjustment_id", "stock_adjustments", "Validated", "variant_id,location_id,lot_number,quantity"),
        ("stock_transfer_line", "transfer_id", "stock_transfers", "Validated", "variant_id,from_location_id,to_location_id,lot_id,quantity"),
        ("inventory_count_lines", "count_id", "inventory_counts", "Validated", "variant_id,location_id,lot_id,lot_number,expected_qty,counted_qty"),
        ("cash_movements", "cash_session_id", "cash_sessions", "Closed", "cash_session_id,type,amount,payment_id,reason,at"),
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION core_frozen_row() RETURNS trigger AS $$
                DECLARE
                    frozen text[] := string_to_array(TG_ARGV[0], ',');
                    cols text[] := string_to_array(TG_ARGV[1], ',');
                    never_back text[] := CASE WHEN TG_NARGS > 2 THEN string_to_array(TG_ARGV[2], ',') ELSE '{}'::text[] END;
                    o jsonb := to_jsonb(OLD);
                    n jsonb;
                    c text;
                BEGIN
                    IF NOT (COALESCE(o->>'status', '*') = ANY (frozen) OR '*' = ANY (frozen)) THEN
                        RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
                    END IF;
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION '% % is immutable once % (DELETE refused)', TG_TABLE_NAME, o->>'id', COALESCE(o->>'status', 'recorded');
                    END IF;
                    n := to_jsonb(NEW);
                    IF (n->>'status') = ANY (never_back) THEN
                        RAISE EXCEPTION '% % cannot go back from % to % (UPDATE refused)', TG_TABLE_NAME, o->>'id', o->>'status', n->>'status';
                    END IF;
                    FOREACH c IN ARRAY cols LOOP
                        IF (o->c) IS DISTINCT FROM (n->c) THEN
                            RAISE EXCEPTION '%.% is immutable once % (UPDATE refused)', TG_TABLE_NAME, c, COALESCE(o->>'status', 'recorded');
                        END IF;
                    END LOOP;
                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;

                -- Lines of a frozen document: no insert (except in the transaction that writes the header), no delete, and the
                -- listed columns cannot change.
                -- TG_ARGV: parent table, foreign key column, frozen parent statuses, frozen columns.
                CREATE OR REPLACE FUNCTION core_frozen_line() RETURNS trigger AS $$
                DECLARE
                    o jsonb := CASE WHEN TG_OP = 'INSERT' THEN NULL ELSE to_jsonb(OLD) END;
                    n jsonb := CASE WHEN TG_OP = 'DELETE' THEN NULL ELSE to_jsonb(NEW) END;
                    parent uuid := (COALESCE(o, n)->>TG_ARGV[1])::uuid;
                    st text;
                    header_xmin bigint;
                    now_txid bigint := txid_current();
                    written_now boolean;
                    c text;
                BEGIN
                    EXECUTE format('SELECT status, xmin::text::bigint FROM %I WHERE id = $1', TG_ARGV[0]) INTO st, header_xmin USING parent;
                    -- written_now: the header was created (or last written) by this very transaction, e.g. a counter sale
                    -- inserts its invoice already paid together with its lines. A visible row whose writer is still in
                    -- progress can only be ours (EF writes inside savepoints, so its xmin may be a subtransaction id).
                    IF header_xmin > 2 THEN -- 0-2 are special ids (invalid, bootstrap, frozen)
                        -- Place the 32-bit xmin next to the current 64-bit txid; sub-transaction (savepoint) ids are a little
                        -- higher than the top-level id, so the nearest value either side is the right one.
                        header_xmin := header_xmin - (now_txid & 4294967295);
                        IF header_xmin > 2147483648 THEN header_xmin := header_xmin - 4294967296;
                        ELSIF header_xmin < -2147483648 THEN header_xmin := header_xmin + 4294967296; END IF;
                        header_xmin := now_txid + header_xmin;
                        written_now := txid_status(header_xmin) = 'in progress';
                    END IF;
                    IF st IS NULL OR NOT (st = ANY (string_to_array(TG_ARGV[2], ','))) THEN
                        RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
                    END IF;
                    IF TG_OP = 'INSERT' AND COALESCE(written_now, false) THEN
                        RETURN NEW;
                    END IF;
                    IF TG_OP <> 'UPDATE' THEN
                        RAISE EXCEPTION '% of % % is immutable once % (% refused)', TG_TABLE_NAME, TG_ARGV[0], parent, st, TG_OP;
                    END IF;
                    FOREACH c IN ARRAY string_to_array(TG_ARGV[3], ',') LOOP
                        IF (o->c) IS DISTINCT FROM (n->c) THEN
                            RAISE EXCEPTION '%.% of % % is immutable once % (UPDATE refused)', TG_TABLE_NAME, c, TG_ARGV[0], parent, st;
                        END IF;
                    END LOOP;
                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;

                -- An invoice number only changes when a counter ticket becomes an invoice (TK-… → FA-…, ticket number kept).
                CREATE OR REPLACE FUNCTION invoices_number_frozen() RETURNS trigger AS $$
                BEGIN
                    IF OLD.status <> 'Draft' AND (NEW.number IS DISTINCT FROM OLD.number OR NEW.kind IS DISTINCT FROM OLD.kind)
                       AND NOT (OLD.kind = 'Ticket' AND NEW.kind = 'Invoice' AND NEW.ticket_number = OLD.number) THEN
                        RAISE EXCEPTION 'invoices.number is immutable once issued (UPDATE refused)';
                    END IF;
                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;
                CREATE TRIGGER trg_invoices_number_frozen BEFORE UPDATE ON invoices FOR EACH ROW EXECUTE FUNCTION invoices_number_frozen();
                """);

            foreach (var (table, statuses, columns, neverBack) in Documents)
            {
                migrationBuilder.Sql($"CREATE TRIGGER trg_{table}_frozen BEFORE UPDATE OR DELETE ON {table} FOR EACH ROW EXECUTE FUNCTION core_frozen_row('{statuses}', '{columns}', '{neverBack}');");
            }

            foreach (var (table, foreignKey, parent, statuses, columns) in Lines)
            {
                migrationBuilder.Sql($"CREATE TRIGGER trg_{table}_frozen BEFORE INSERT OR UPDATE OR DELETE ON {table} FOR EACH ROW EXECUTE FUNCTION core_frozen_line('{parent}', '{foreignKey}', '{statuses}', '{columns}');");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Documents.Select(d => d.Table).Concat(Lines.Select(l => l.Table)))
            {
                migrationBuilder.Sql($"DROP TRIGGER IF EXISTS trg_{table}_frozen ON {table};");
            }

            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_invoices_number_frozen ON invoices;
                DROP FUNCTION IF EXISTS invoices_number_frozen();
                DROP FUNCTION IF EXISTS core_frozen_line();
                DROP FUNCTION IF EXISTS core_frozen_row();
                """);
        }
    }
}
