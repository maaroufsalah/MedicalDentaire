# Deployment — https://altima.ma (default domain of the application on this VPS)

The recette stack runs on the shared VPS next to other projects, with the same method as them: Docker Compose
under `/opt/<project>`, containers published on `127.0.0.1` only, one Nginx vhost per project in
`sites-available` (linked in `sites-enabled`), Let's Encrypt certificates through certbot `--webroot`, and the
host PostgreSQL 17 cluster.

## 1. Layout

| Path | Content |
|---|---|
| `/opt/medicaldentaire/app` | git clone of the public repository, branch `develop` |
| `/opt/medicaldentaire/.env.prod` | settings and secrets (mode 600, never in git) — template: `.env.prod.example` |
| `/opt/medicaldentaire/recette-accounts.txt` | initial passwords of the test accounts (mode 600) |
| `/opt/medicaldentaire/storage` | all files, owned by uid 1654 (`app` user of the API image), never served by Nginx: `tenants/{tenantId}/branding/` (logos and icons), `vitrine/` (public site images), `products/{productId}/images/`, `documents/{type}/{yyyy}/{numéro}.pdf` (archived validated documents, immutable), `attachments/{entity}/{id}/` (receipt photos, delivery proofs, signatures), `imports/{yyyy-mm}/` (imported workbooks), `exports/` (temporary, purged after 7 days). Files from before 2026-12-04 (`2026/12/…`) are moved into this tree by the API's storage worker on start |
| `/opt/medicaldentaire/storage/keys` | ASP.NET Core Data Protection key ring (`DataProtection__KeysPath=/data/storage/keys` in the container): encrypts the SMTP password stored in the database. Created by the API on first use |
| `/opt/medicaldentaire/state` | `current` / `previous` image tags (git short SHA) |
| `/opt/medicaldentaire/backups` | database dumps taken before each deployment (last 10 kept) |
| `/etc/nginx/sites-available/medicaldentaire-altima.conf` | copy of `deploy/nginx/medicaldentaire-altima.conf` (altima.ma; www.altima.ma → 301) |

| Service | Listens on | Notes |
|---|---|---|
| `medicaldentaire-api-1` | `127.0.0.1:4131` (host network) | ASP.NET Core, `/health` checks PostgreSQL |
| `medicaldentaire-web-1` | `127.0.0.1:4133` → 3000 | Next.js standalone |
| Nginx | 80 / 443 | `/` → web, `/api/` and `/health` → api |
| PostgreSQL (host) | `127.0.0.1:5432` | database and role `medicaldentaire_recette` (no superuser) |

Why the API uses the host network: the host `pg_hba.conf` already accepts password logins from `127.0.0.1`.
A bridge network would need a new `pg_hba.conf` line, and the PostgreSQL configuration and the firewall stay
untouched (port 5432 remains closed from outside). The API binds to `127.0.0.1` only, so nothing new is exposed.

## 2. First installation (done once)

```bash
ssh nocido
# Free loopback ports
ss -ltn | grep -E ':413[13] ' || echo free
# Database and role (as postgres, peer auth)
sudo -u postgres psql -c "CREATE ROLE medicaldentaire_recette LOGIN PASSWORD '<generated>' NOSUPERUSER NOCREATEDB NOCREATEROLE;"
sudo -u postgres psql -c "CREATE DATABASE medicaldentaire_recette OWNER medicaldentaire_recette;"
sudo -u postgres psql -c "REVOKE ALL ON DATABASE medicaldentaire_recette FROM PUBLIC;"
# Folders, settings, code
sudo mkdir -p /opt/medicaldentaire/{state,backups,storage}
sudo chown ubuntu:ubuntu /opt/medicaldentaire /opt/medicaldentaire/{state,backups}
sudo chown 1654:1654 /opt/medicaldentaire/storage
git clone -b develop https://github.com/maaroufsalah/MedicalDentaire.git /opt/medicaldentaire/app
cp /opt/medicaldentaire/app/.env.prod.example /opt/medicaldentaire/.env.prod && chmod 600 /opt/medicaldentaire/.env.prod
# fill in DB_PASSWORD, JWT_SECRET (openssl rand -base64 48), PUBLIC_URL, SEED_PASSWORD_* ...
/opt/medicaldentaire/app/deploy/deploy.sh --seed
```

`--seed` loads the demo tenant (fictitious data) and one account per role. Outside development the seed refuses
to run unless every `SEED_PASSWORD_*` is set, so the shared dev password is never used on a server.

Nginx and certificate:

```bash
# 1) First time only, before the certificate exists: install the port-80 server block of the file alone
#    (ACME challenge + redirect), link it, test, reload, then get the certificate for both names:
sudo ln -s /etc/nginx/sites-available/medicaldentaire-altima.conf /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
sudo certbot certonly --webroot -w /var/www/certbot -d altima.ma -d www.altima.ma --cert-name altima.ma
# 2) Then the whole file (www.altima.ma → 301 https://altima.ma, altima.ma → web + API):
sudo cp /opt/medicaldentaire/app/deploy/nginx/medicaldentaire-altima.conf /etc/nginx/sites-available/
sudo nginx -t && sudo systemctl reload nginx
```

Renewal is automatic (certbot timer, webroot authenticator, like the other certificates of the VPS).

History: until 2026-12-04 the stack was served on a temporary sub-domain (vhost `medicaldentaire-recette.conf`); that
vhost and its certificate were removed when `altima.ma` became the default domain. The application finds the tenant
from the host: `altima.ma` is a tenant domain of « Altima Solutions » (table `tenant_domains`), and on a tenant's
domain only that tenant's accounts can sign in.

### Internal access (tenant « Démo Guide », automated tests)

« Démo Guide » has no public domain: its accounts are refused on `altima.ma`. Reach the web container through an SSH
tunnel instead (the browser talks to `http://localhost:14133`, which no tenant owns):

```bash
ssh -o ServerAliveInterval=30 -N -L 14133:127.0.0.1:4133 nocido
# then, from frontend/: $env:GUIDE_PASSWORD='…'; pnpm demo:check   (default base URL http://localhost:14133)
```

Sign-ins through the tunnel reach the API from the web container (127.0.0.1), listed in `E2E_EXEMPT_IPS` on the
recette so the scenario is not throttled.

## 3. Update

```bash
ssh nocido
/opt/medicaldentaire/app/deploy/deploy.sh
```

Steps: `git pull` of `develop` → build of the `api`, `web`, `dbtool` images tagged with the commit SHA → dump of
`medicaldentaire_recette` into `/opt/medicaldentaire/backups` → `dbtool migrate` → `up -d` → health check of
both containers and of the loopback ports. If the health check fails, the previous images are started again
automatically. A failed dump or migration stops the script before anything changes.

Status: `deploy/deploy.sh status`.

If `deploy/deploy.sh` itself changed in the update, it is the new version that runs from the next call.

## 4. Rollback

```bash
/opt/medicaldentaire/app/deploy/deploy.sh rollback
```

Restarts the images of the previous successful deployment (they stay in the local Docker cache). The database is
not rolled back: migrations are additive in Phase 1. If one must be undone, restore the dump taken just before
the faulty deployment:

```bash
docker stop medicaldentaire-api-1
sudo -u postgres pg_restore --clean --if-exists -d medicaldentaire_recette /opt/medicaldentaire/backups/predeploy_<...>.dump
/opt/medicaldentaire/app/deploy/deploy.sh rollback
```

## 5. Logs

```bash
docker logs -f --tail 200 medicaldentaire-api-1     # JSON (Serilog), one line per request
docker logs -f --tail 200 medicaldentaire-web-1
sudo tail -f /var/log/nginx/access.log /var/log/nginx/error.log
```

Docker logs rotate (10 MB × 5 files per container).

## 6. Backups

- **Daily**: the host backup script `/opt/pg-hote-backup/backup.sh` (cron `/etc/cron.d/pg-hote-backup`) dumps
  every database of the cluster, `medicaldentaire_recette` included, into `/opt/backups/daily` (14 days).
- **Before each deployment**: `deploy.sh` writes `/opt/medicaldentaire/backups/predeploy_*.dump` (last 10).
- **Manual**: `sudo -u postgres pg_dump -Fc -d medicaldentaire_recette > /tmp/md_$(date +%F).dump`.
- **Files**: the same host script archives the whole `/opt/medicaldentaire/storage` folder daily
  (`pghote_medicaldentaire-storage_<stamp>.tar.zst`, same retention) — tenant tree, archived PDFs and Data Protection
  keys included (checked 2026-12-04: archive of the day present). Restore: `sudo tar -C /opt/medicaldentaire -I zstd -xf <archive>`
  then `sudo chown -R 1654:1654 /opt/medicaldentaire/storage`.

## 7. Compose files

| File | Use |
|---|---|
| `docker-compose.prod.yml` | recette / production on the VPS (host PostgreSQL), driven by `deploy/deploy.sh` |
| `docker-compose.dev.yml` | **development only**: self-contained stack with its own PostgreSQL container, never used on the VPS |

## 8. Settings reference (`.env.prod`)

| Variable | Use |
|---|---|
| `PUBLIC_URL` | public origin, passed to the API as `App__PublicUrl` (for absolute links: WooCommerce webhooks, e-mails in Phase 2) |
| `API_PORT`, `WEB_PORT` | loopback ports, must match the Nginx vhost |
| `DB_*` | host PostgreSQL connection |
| `JWT_SECRET` | access-token signing key (≥ 32 bytes) |
| `STORAGE_DIR` | host folder mounted as `/data/storage` |
| `DataProtection__KeysPath` (set in `docker-compose.prod.yml`, not in `.env.prod`) | `/data/storage/keys`: the Data Protection key ring lives in the mounted storage volume, so it survives redeployments and is part of the daily storage backup. **Losing or replacing this folder makes the stored SMTP password unreadable**: the API then answers `MAIL_PASSWORD_UNREADABLE` and the administrator types the password again in Paramètres → E-mail |
| `Mail__PollSeconds` (optional) | how often the API sends the queued e-mails (default 10 s) |
| `SEED_PASSWORD_*` | initial passwords of the seeded accounts (used only when an account is created) |
| `APP_ENVIRONMENT` | `Production` (default) or `Recette`. Only `Recette` lets the seed store simple test passwords and honour `SEED_RESET_PASSWORDS` |
| `SEED_ADMIN_EMAIL` | administrator sign-in address (recette: `admin@gmail.com`); an existing `admin@demo.ma` is renamed on the next seed |
| `SEED_RESET_PASSWORDS` | recette only: re-apply `SEED_PASSWORD_*` to existing accounts on the next seed (refused in Production) |
| `GUIDE_PASSWORD` | password of `admin@md-guide.test` and of every account the demo guide creates (`deploy/reset-demo.sh`, passed to the dbtool as `Seed__Passwords__guide`) |

Sign-in protection: 5 failed sign-ins on one account lock it for 15 minutes; 5 failures from one IP block that IP for
15 minutes (HTTP 429). Re-seed the recette passwords: set `SEED_RESET_PASSWORDS=true`, run
`docker compose --env-file /opt/medicaldentaire/.env.prod -f /opt/medicaldentaire/app/docker-compose.prod.yml -p medicaldentaire --profile tools run --rm dbtool seed`,
then set it back to `false`.

E-mail (MAIL-01): the SMTP server is configured per tenant in the app (Paramètres → E-mail), disabled by default;
no SMTP secret is ever in `.env.prod` or in git. E-mails are queued in the `outbound_emails` table and sent by a
background worker of the API (5 attempts: 1, 5, 15, 60 min). One API instance only: a second instance would need a
row lock on the queue first. Outbound SMTP ports (587/465) must be allowed by the VPS firewall for the API container
(host network).

In production the auth cookies are `Secure`, `HttpOnly` (except the non-secret session marker) and
`SameSite=Strict`. The web and the API share one origin, so no CORS is configured.

## 9. Phase 2 readiness

- WooCommerce webhooks reach the API through the same vhost (`/api/...`); `PUBLIC_URL` gives the callback base.
- The in-app assistant can be added as another container on a loopback port with its own `location ^~ /api/assistant/`
  block, the same pattern as the other projects of the VPS.

## 10. Remise à zéro de la démo

```bash
ssh nocido /opt/medicaldentaire/app/deploy/reset-demo.sh
```

The demo guide (`docs/recette/SCENARIO.md`) runs in its own tenant « Démo Guide » (slug `guide`, accounts
`@md-guide.test`), separate from the `demo` tenant used by the end-to-end tests. The script dumps the database into
`/opt/medicaldentaire/backups/prereset_*.dump` (last 10), then runs `dbtool reset-demo` with the images of the current
deployment (no pull, build or migration): in one transaction it hard-deletes every row of the `guide` tenant (every
table carrying `tenant_id`, found from the EF model, plus the Identity links of its users and roles), then recreates
the starting state — administrator `admin@md-guide.test`, the standard roles except Livreur, VAT rates, payment terms,
default account mappings, warehouse `CAS` with its five locations and register `CAISSE-1`; no company profile,
product, partner or document. Only the `guide` slug can be purged (hard-coded); other tenants are never touched. A
failure rolls everything back. `GUIDE_PASSWORD` must be set in `.env.prod`; the stock journal's append-only trigger
is switched off for the purge inside the transaction only (the table is locked for the few seconds it lasts).
