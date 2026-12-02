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
_(updated ticket by ticket)_

## Open points
- QuestPDF licence: Community licence for now — to validate with the client.
- WooCommerce: Phase 2 (designed in ARCHITECTURE §5, not built).
