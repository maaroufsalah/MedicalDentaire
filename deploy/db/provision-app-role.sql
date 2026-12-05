-- Row-level security roles of one MedicalDentaire environment (idempotent: safe to run again, e.g. after a
-- password rotation or a restore). Run as the cluster superuser, the password on stdin so it never shows in a
-- process list or in sudo's log:
--
--   { printf '\\set app_password %s\n' "'$APP_PASSWORD'"; cat deploy/db/provision-app-role.sql; } \
--     | sudo -u postgres psql -X -v env=recette -f -
--
-- Variables: env (dev | test | recette | prod, required), app_password (required, hex: openssl rand -hex 24),
-- owner_log (optional, log_statement of the migration role: mod by default, ddl for the test database whose
-- schemas are created and dropped by every test run).
--
-- Roles (database medicaldentaire_<env>):
--   medicaldentaire_<env>      owner of the database and of every table = migration / super-admin role. BYPASSRLS,
--                              traced (log_statement set here by the superuser: the role cannot switch it off).
--                              Used only by the DbTool (migrate, seed, reset-demo), never by the running API.
--   medicaldentaire_<env>_app  the API: LOGIN, no superuser, NO BYPASSRLS, no DDL; SELECT/INSERT/UPDATE/DELETE on
--                              tables, USAGE/SELECT on sequences, EXECUTE on functions (the SECURITY DEFINER lookups).
--                              Row-level security policies (migration RowLevelSecurity) restrict it to the tenant
--                              set per transaction (app.tenant_id).
-- Only medicaldentaire_* roles and databases are touched.

\set ON_ERROR_STOP on
-- Never write the password into the server log, whatever the cluster's log_statement.
SET log_statement = 'none';

\if :{?env}
\else
  \echo 'Missing -v env=dev|test|recette|prod'
  \quit
\endif
\if :{?app_password}
\else
  \echo 'Missing app_password (send "\\set app_password ..." on stdin before the script)'
  \quit
\endif
\if :{?owner_log}
\else
  \set owner_log mod
\endif

SELECT :'env' IN ('dev', 'test', 'recette', 'prod') AS env_ok,
       :'owner_log' IN ('ddl', 'mod', 'all') AS log_ok,
       length(:'app_password') >= 32 AS password_ok \gset
\if :env_ok
\else
  \echo 'env must be dev, test, recette or prod'
  \quit
\endif
\if :log_ok
\else
  \echo 'owner_log must be ddl, mod or all'
  \quit
\endif
\if :password_ok
\else
  \echo 'app_password must be at least 32 characters'
  \quit
\endif

\set db medicaldentaire_ :env
\set owner :db
\set app :db _app

SELECT EXISTS (SELECT 1 FROM pg_database WHERE datname = :'db') AND EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'owner') AS ready \gset
\if :ready
\else
  \echo 'Database or owner role missing: create them first (docs/DEPLOY.md)'
  \quit
\endif

-- Migration / super-admin role: bypasses RLS (owner of the SECURITY DEFINER functions, seeds every tenant), traced.
SELECT format('ALTER ROLE %I BYPASSRLS NOSUPERUSER NOCREATEROLE', :'owner') \gexec
SELECT format('ALTER ROLE %I SET log_statement = %L', :'owner', :'owner_log') \gexec

-- Application role.
SELECT format('CREATE ROLE %I LOGIN', :'app') WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'app') \gexec
SELECT format('ALTER ROLE %I LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEDB NOCREATEROLE NOREPLICATION INHERIT PASSWORD %L',
              :'app', :'app_password') \gexec

-- Database access: nobody but the two roles (other projects share the cluster).
SELECT format('REVOKE ALL ON DATABASE %I FROM PUBLIC', :'db') \gexec
SELECT format('GRANT CONNECT ON DATABASE %I TO %I', :'db', :'app') \gexec

\connect :db
SET log_statement = 'none';

-- Existing objects of the public schema (recette / prod / dev; the test schemas are granted by the test factory).
SELECT format('GRANT USAGE ON SCHEMA public TO %I', :'app') \gexec
SELECT format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO %I', :'app') \gexec
SELECT format('GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO %I', :'app') \gexec
SELECT format('GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO %I', :'app') \gexec
-- The migration history is the migration role's business.
SELECT format('REVOKE ALL ON TABLE public.__ef_migrations_history FROM %I', :'app')
 WHERE to_regclass('public.__ef_migrations_history') IS NOT NULL \gexec

-- Objects the migration role creates later (any schema): granted automatically.
SELECT format('ALTER DEFAULT PRIVILEGES FOR ROLE %I GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO %I', :'owner', :'app') \gexec
SELECT format('ALTER DEFAULT PRIVILEGES FOR ROLE %I GRANT USAGE, SELECT ON SEQUENCES TO %I', :'owner', :'app') \gexec
SELECT format('ALTER DEFAULT PRIVILEGES FOR ROLE %I REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC', :'owner') \gexec
SELECT format('ALTER DEFAULT PRIVILEGES FOR ROLE %I GRANT EXECUTE ON FUNCTIONS TO %I', :'owner', :'app') \gexec

SELECT r.rolname, r.rolsuper, r.rolbypassrls, r.rolcreatedb, r.rolcanlogin,
       (SELECT array_to_string(s.setconfig, ',') FROM pg_db_role_setting s WHERE s.setrole = r.oid AND s.setdatabase = 0) AS settings
  FROM pg_roles r WHERE r.rolname IN (:'owner', :'app') ORDER BY 1;
