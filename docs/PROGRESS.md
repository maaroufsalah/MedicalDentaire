# Progress

Read this first. Each ticket lists what was done and how to test it. Decisions are in `ARCHITECTURE.md` §8, open points at the end of this file.

## How to run everything locally
See `README.md` (SSH tunnel → user-secrets → `dbtool seed` → API → web). Demo accounts: `DemoSeeder.cs` (admin, warehouse, sales, purchasing, cashier — one role each).

## Phase 0 — Foundations ✅

| Ticket | Done | How to test |
|---|---|---|
| P0-01 Monorepo | `backend/` (.NET 10, slnx, central packages), `frontend/` (Next 16, pnpm), `docs/`, `.env.example`, README | `dotnet build` in backend, `pnpm build` in frontend |
| P0-02 Dev DB | `medicaldentaire_dev` on the VPS, owned by role `medicaldentaire_dev` (no superuser, no createdb/createrole). Nothing else touched on the VPS | `dotnet run --project tools/MedicalDentaire.DbTool -- seed` |
| P0-03 Backend base | In-house dispatcher (validation → logging → transaction), ProblemDetails with stable `code`, paging helpers, Serilog, health check, OpenAPI + Scalar (`/scalar` in dev) | `GET http://localhost:5080/health` |
| P0-04 Multi-tenancy | `TenantId` on every row, EF named filters Tenant + SoftDelete (fail closed), automatic stamping, tenant change forbidden | Integration tests |
| P0-05 Auth | Identity Core + JWT (15 min) + single-use refresh token (14 days) in httpOnly cookies, lockout after 5 failures, rate-limited auth endpoints, permission policies `Module.Action` | Log in on `/fr/login`; wrong password → message; `dotnet test` |
| P0-06 Audit | SaveChanges collector writes one `audit_logs` row per change (before/after, secrets redacted) + explicit `IAuditTrail` events | Change anything, then `select * from audit_logs` |
| P0-07 Shell & theme | Collapsible sidebar (remembered), topbar, global search (Ctrl/⌘+K), OKLCH tokens light/dark/system, IBM Plex Sans / Arabic / Mono | Toggle theme in the topbar; collapse the sidebar |
| P0-08 i18n + RTL | `/fr /ar /en`, `dir=rtl` for Arabic, logical classes only (enforced by `scripts/check-logical-css.mjs`), catalogue parity check | Switch to العربية: sidebar moves to the right |
| P0-09 Front auth | Login page, silent refresh on 401, route gate in `proxy.ts`, permission-filtered navigation | Log in as `magasin@demo.ma`: only warehouse screens show |
| P0-10 Delivery | Dockerfiles (API, DbTool, web standalone), `docker-compose.yml` (not run locally), GitHub Actions CI (backend build+tests on Postgres, frontend checks+build) | — |

Tests: backend 9/9 (unit + integration on a throwaway schema of the dev DB), Playwright smoke 2/2 (fr + ar).

## Phase 1 — in progress

| Ticket | Done | How to test |
|---|---|---|
| REF Reference data | Company profile (ICE, IF, RC, Patente, CNSS, bank), VAT 20/14/10/7/0 with one default, payment terms (incl. end of month), numbering per document type and year (prefix/padding editable, counter never goes back), units, brands, category tree, users & roles (permission matrix), audit log | Paramètres → Société / TVA & conditions / Utilisateurs & rôles / Journal d'audit. Log in as `caisse@demo.ma`: settings are read-only (403 on save) |
| PRD Products | Products + variants (SKU unique per tenant), medical fields (manufacturer, ref, device class, registration), lot/expiry tracking on by default, several barcodes per variant (unique, EAN check digit verified), internal EAN-13 generated (prefix 20-29), price lists HT with quantity breaks, labels A4 / thermal 50×30 / 40×25 PDF + ZPL, Excel export/import (upsert by SKU, error report), global search (Ctrl+K) | Catalogue → Produits: scan (or type + Enter) a barcode anywhere on the list → the product opens. Create a product without barcode → an internal `21…` EAN-13 appears. Étiquettes → scan products → PDF / ZPL |
| PTN Partners | Customers typed (dental office, doctor, clinic, laboratory, reseller, individual), ICE/IF/RC, payment term, credit limit, price list (own → type → default), suppliers, contacts and addresses | Tiers → Clients → "Listes de prix par type" |
| STK Stock engine | Warehouses/locations (receiving, quarantine), immutable journal (DB trigger), levels per variant/location/lot updated under row lock in the same transaction, lots + expiry, serials (one per unit), CUMP on receipt, FEFO reservations, expired/blocked lot never sold, adjustments with reason, transfers (FEFO source proposal), scan inventory (full/cycle, location labels switch the current location), alerts D-90/D-30/D-0 + low/out of stock, lot recall (receipts, remaining stock, customers delivered, CSV, block lot) | Stock → Niveaux (click a row: detail by lot/location), Inventaires → new cycle count → scan `A-01` then products. Rappel de lot → type a lot number from the receipt (e.g. `L2612-SEP60`) |
| PUR Purchasing & receipt | Purchase orders (status flow), **goods receipt by scan** (GS1 fills lot/expiry/serial, progress bar, put-away location, partial receipt, discrepancies missing/excess/damaged/non-compliant with reason + photo, rejected qty kept out of stock), validation → stock + CUMP + PO status + label proposal, receipt without order (own permission, audited), supplier invoices from receipts, supplier returns | Achats → Commandes → `BC-2026-00005` (confirmed, seeded) → Réceptionner → scan e.g. `(01)06110000010009(17)281130(10)LOT1` → Valider → print labels |

Tests: backend 30/30 (unit + integration incl. tenant isolation, permissions on every endpoint, stock rules, partial receipt + CUMP).

## Open points
- QuestPDF licence: Community licence for now — to validate with the client.
- WooCommerce: Phase 2 (designed in ARCHITECTURE §5, not built).
