namespace MedicalDentaire.Infrastructure.Persistence;

/// <summary>
/// SQL of the row-level security layer (D141), used by migrations. Everything targets <c>current_schema()</c>, never a
/// hard-coded <c>public</c>: the integration tests migrate a throwaway schema each.
/// </summary>
public static class TenantRlsSql
{
    /// <summary>
    /// Enables and forces RLS with the <c>tenant_isolation</c> policy on every table of the schema that has a
    /// <c>tenant_id</c> column. Idempotent: a migration that adds a tenant table runs it again
    /// (<c>migrationBuilder.Sql(TenantRlsSql.ApplyPolicies)</c>); the guard test fails if one forgets.
    /// </summary>
    public const string ApplyPolicies = """
        DO $rls$
        DECLARE
            t record;
            tenant_expr constant text := 'tenant_id = NULLIF(current_setting(''app.tenant_id'', true), '''')::uuid';
        BEGIN
            FOR t IN
                SELECT c.relname
                  FROM pg_class c
                  JOIN pg_namespace n ON n.oid = c.relnamespace
                  JOIN pg_attribute a ON a.attrelid = c.oid AND a.attname = 'tenant_id' AND NOT a.attisdropped
                 WHERE n.nspname = current_schema() AND c.relkind IN ('r', 'p')
            LOOP
                EXECUTE format('ALTER TABLE %I.%I ENABLE ROW LEVEL SECURITY', current_schema(), t.relname);
                EXECUTE format('ALTER TABLE %I.%I FORCE ROW LEVEL SECURITY', current_schema(), t.relname);
                IF NOT EXISTS (SELECT 1 FROM pg_policies p
                                WHERE p.schemaname = current_schema() AND p.tablename = t.relname AND p.policyname = 'tenant_isolation') THEN
                    EXECUTE format('CREATE POLICY tenant_isolation ON %I.%I USING (%s) WITH CHECK (%s)',
                                   current_schema(), t.relname, tenant_expr, tenant_expr);
                END IF;
            END LOOP;
        END
        $rls$;
        """;

    public const string DropPolicies = """
        DO $rls$
        DECLARE
            t record;
        BEGIN
            FOR t IN
                SELECT p.tablename FROM pg_policies p WHERE p.schemaname = current_schema() AND p.policyname = 'tenant_isolation'
            LOOP
                EXECUTE format('DROP POLICY tenant_isolation ON %I.%I', current_schema(), t.tablename);
                EXECUTE format('ALTER TABLE %I.%I NO FORCE ROW LEVEL SECURITY', current_schema(), t.tablename);
                EXECUTE format('ALTER TABLE %I.%I DISABLE ROW LEVEL SECURITY', current_schema(), t.tablename);
            END LOOP;
        END
        $rls$;
        """;

    /// <summary>
    /// The only cross-tenant reads the application role may make: narrow SECURITY DEFINER lookups owned by the
    /// migration role (which bypasses RLS), each returning tenant ids for one precise question, never business rows.
    /// The search_path is pinned to the schema (plus pg_temp last) so a caller cannot redirect the table names.
    /// EXECUTE is revoked from PUBLIC; the application role gets it from the provisioning script's default privileges
    /// (deploy/db/provision-app-role.sql).
    /// </summary>
    public const string CreateLookupFunctions = """
        CREATE OR REPLACE FUNCTION md_tenant_of_user_email(p_normalized_email text) RETURNS uuid
            LANGUAGE sql STABLE SECURITY DEFINER
            AS $f$ SELECT u.tenant_id FROM users u WHERE u.normalized_email = p_normalized_email ORDER BY u.id LIMIT 1 $f$;

        CREATE OR REPLACE FUNCTION md_tenant_of_user(p_user_id uuid) RETURNS uuid
            LANGUAGE sql STABLE SECURITY DEFINER
            AS $f$ SELECT u.tenant_id FROM users u WHERE u.id = p_user_id $f$;

        CREATE OR REPLACE FUNCTION md_tenant_of_public_file(p_file_id uuid) RETURNS uuid
            LANGUAGE sql STABLE SECURITY DEFINER
            AS $f$ SELECT f.tenant_id FROM file_objects f WHERE f.id = p_file_id AND f.is_public AND NOT f.is_deleted $f$;

        CREATE OR REPLACE FUNCTION md_tenant_of_host(p_host text) RETURNS uuid
            LANGUAGE sql STABLE SECURITY DEFINER
            AS $f$ SELECT d.tenant_id FROM tenant_domains d WHERE d.host = p_host $f$;

        CREATE OR REPLACE FUNCTION md_due_outbound_emails(p_now timestamptz, p_limit integer)
            RETURNS TABLE (email_id uuid, email_tenant_id uuid)
            LANGUAGE sql STABLE SECURITY DEFINER
            AS $f$
                SELECT e.id, e.tenant_id FROM outbound_emails e
                 WHERE e.status = 'Queued' AND e.next_attempt_at <= p_now
                 ORDER BY e.next_attempt_at
                 LIMIT least(greatest(p_limit, 0), 100)
            $f$;

        DO $fn$
        DECLARE
            f text;
        BEGIN
            FOREACH f IN ARRAY ARRAY['md_tenant_of_user_email(text)', 'md_tenant_of_user(uuid)', 'md_tenant_of_public_file(uuid)',
                                     'md_tenant_of_host(text)', 'md_due_outbound_emails(timestamptz, integer)']
            LOOP
                EXECUTE format('ALTER FUNCTION %I.%s SET search_path = %I, pg_temp', current_schema(), f, current_schema());
                EXECUTE format('REVOKE ALL ON FUNCTION %I.%s FROM PUBLIC', current_schema(), f);
            END LOOP;
        END
        $fn$;
        """;

    public const string DropLookupFunctions = """
        DROP FUNCTION IF EXISTS md_tenant_of_user_email(text);
        DROP FUNCTION IF EXISTS md_tenant_of_user(uuid);
        DROP FUNCTION IF EXISTS md_tenant_of_public_file(uuid);
        DROP FUNCTION IF EXISTS md_tenant_of_host(text);
        DROP FUNCTION IF EXISTS md_due_outbound_emails(timestamptz, integer);
        """;
}
