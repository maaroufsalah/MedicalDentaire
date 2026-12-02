# Progress — handover document

This file is the single source for resuming work. Read it first, then `ARCHITECTURE.md` §8 (decisions) and `DATA_MODEL.md`.

## 1. Exact state (2026-12-02)

| Item | Value |
|---|---|
| Branch | `develop` (pushed to `origin`); `main` holds only the initial commit `c215297` |
| Last code commit | `3f595fa` feat(sales,payments): sales chain, payments, cash sessions and counter sale (API) |
| Migrations (all applied on `medicaldentaire_dev`) | Foundations, CatalogReference, Products, Partners, Stock, Purchasing, Sales, Payments |
| Backend tests | **34/34 green** (`dotnet test --solution MedicalDentaire.slnx`): unit + integration on a throwaway schema of the dev DB |
| Frontend checks | typecheck, ESLint (0 errors, 3 warnings), message parity (632 keys), RTL lint — all green; Playwright smoke 2/2 (fr + ar) at Phase 0 |
| Dev database | `medicaldentaire_dev` on the VPS, role `medicaldentaire_dev` (no superuser). Seeded: tenant `demo`, 5 users, 12 products / 17 variants, 3 price lists, 7 customers, 4 suppliers, 2 warehouses, opening stock via validated receipts, 1 confirmed PO to receive (`BC-2026-00005`), 6 sales orders (deliveries, invoices, payments), 1 quote, register `CAISSE-1` |
| Servers | API and web stopped. SSH tunnel left running (see §5 to restart it) |

Demo accounts: see `backend/src/MedicalDentaire.Infrastructure/Persistence/Seeding/DemoSeeder.cs` (admin, magasin, ventes, achats, caisse @demo.ma; dev password in the same file).

## 2. What works and how to test it

### Phase 0 — Foundations ✅
Login (`/fr/login`), silent token refresh, theme light/dark/system, FR/AR/EN with RTL (sidebar on the right in Arabic), permission-filtered menu, global search Ctrl/⌘+K (products by name/SKU/barcode, customers, suppliers, document numbers), audit log.

### Phase 1 — done (API + screens)
| Module | Test it |
|---|---|
| **Reference data** | Paramètres → Société (ICE 15 digits enforced), TVA & conditions (one default rate, sequences), Utilisateurs & rôles (permission matrix). `caisse@demo.ma` gets 403 when saving settings |
| **Products** | Catalogue → Produits: type/scan a barcode + Enter anywhere on the list → the product opens. New product without barcode → internal EAN-13 `21…` generated. Excel export then re-import → "updated" report. Étiquettes: scan products, PDF A4 / thermal 50×30 / 40×25, ZPL |
| **Partners** | Tiers → Clients: type, ICE, price list (own → type → default, "Listes de prix par type" button), balance column |
| **Stock** | Niveaux (click a row → lots/locations), Mouvements (journal), Ajustements (scan to add, ± quantity, reason), Transferts (FEFO source), Inventaires (cycle count: scan `A-01` then products), Alertes (gloves lot at D-25, compresses at D-70), Rappel de lot (type a lot number from a receipt), lot blocking |
| **Purchasing & receipt** | Achats → Commandes → `BC-2026-00005` → Réceptionner → scan `(01)06110000010009(17)281130(10)LOT1` (GS1: lot + expiry filled) → set damaged qty / reason / photo on a line → Valider → labels proposed. Facture fournisseur from the receipt, Retour fournisseur |

### Phase 1 — API done, screens NOT built yet
Sales (quotes, orders, deliveries, invoices, credit notes), payments, cash sessions, POS. The menu entries exist but lead to 404 pages. The API can be tried in Scalar (`http://localhost:5080/scalar`, logged-in cookie) — the integration tests `SalesTests` and `CashTests` show the full flows.

## 3. Known bugs, gaps and incidents

| # | Item | Cause | Fix / plan |
|---|---|---|---|
| B1 | "Imprimer" buttons on purchase orders and receipts return 404 | PDF endpoints `/api/documents/...` not built yet | Lot NIGHT-02 |
| B2 | Sales / cash menu entries → 404 | Screens not built | Lot NIGHT-01 |
| B3 | Right after the API (re)starts, the first page load can show an empty menu | Requests fail with 500 while the API boots; fixed partially (retry ×3). A reload fixes it | DAY-03: also retry the session query on window focus |
| B4 | Dashboard is a placeholder | Not built | DAY-04 |
| I1 | **Failed background task**: the first SSH tunnel (`ssh -N -L 15432:localhost:5432 nocido`) died when the previous session ended, so DB calls failed after the restart | A background process does not survive the end of a Claude session | Restart the tunnel at the start of each session (§5). A persistent option: run it as a Windows scheduled task or with `autossh` |
| I2 | Yesterday's stop: **disk D: full** (0 bytes), build impossible | Machine disk usage | Space freed by you (7 GB left now, 5.8 GB after Playwright browsers). Keep ≥ 3 GB free; `backend/**/bin,obj` and `frontend/.next` are safe to delete |
| I3 | While the API runs from the preview, `dotnet build`/`test` fail with "file locked" | The running API holds its DLLs | Stop the API before building backend changes |
| G1 | QuestPDF Community licence | Free only < 1 M USD revenue | Open point: validate with the client |
| G2 | Playwright covers only login/theme/RTL | — | DAY-06 extends to reception and sales |

## 4. Remaining work

Legend: **DAY** = 1–2 h, small tickets done while you are here, with a quick test from you between each. **NIGHT** = 3–6 h autonomous block.

### NIGHT-01 — Sales, payments and POS screens (recommended next)
- Tickets: quotes list + editor (send / accept / convert to order), sales orders (price from customer list, confirm = reservation, cancel), delivery notes (picking by scan, lot per line, validate), invoices (from deliveries, issue, credit note), credit notes, payments in/out (allocation to open invoices), cash sessions (open / movements / close with counted amount), POS counter screen (scan, cart, cash/card, change, receipt).
- Depends on: nothing (API done and tested).
- Done when: every sales/cash menu entry works in FR/AR, dark mode checked, typecheck/lint/messages green, one commit per screen group, pushed.
- You test: create a quote for "Clinique Ibn Rochd" → convert → confirm → deliver by scan → invoice → issue → record a cheque → balance drops; open `CAISSE-1`, sell 2 items with cash, close the drawer.

### NIGHT-02 — PDF documents FR/AR + amount in words
- Tickets: QuestPDF base template (company header with ICE/IF/RC/Patente/CNSS, logo, footer with legal mentions), amount in words FR and AR (dirhams/centimes), quote, purchase order, receipt, delivery note, invoice, credit note; FR, AR (RTL) and bilingual; endpoints `/api/documents/{type}/{id}/pdf?lang=`; print buttons wired.
- Depends on: NIGHT-01 for the sales print buttons (API part can start before).
- Done when: each document opens as PDF in FR and AR, totals equal the screen, unit tests for amount in words (e.g. 1 234,50 → "mille deux cent trente-quatre dirhams et cinquante centimes").
- You test: print an issued invoice in FR and AR, check legal mentions and Arabic layout.

### NIGHT-03 — Dashboard + reports + E2E
- Tickets: KPIs (revenue day/month/year, margin from CUMP, orders by channel, top products, stock value, receivables / payables, pending receipts, stock-outs, expiries), Recharts in both themes; Playwright journeys: reception by scan, sale to invoice, POS.
- Depends on: NIGHT-01.
- Done when: dashboard figures match a manual SQL check on the demo data; E2E green in fr and ar.

### DAY-01 — Location labels and Code-128 on documents (1 h)
Print location labels (Code-128) from Entrepôts; done when `A-01` label scans into the count screen. Depends on: none.

### DAY-02 — Customer / supplier statement (1–2 h)
Account statement screen per partner (invoices, credit notes, payments, running balance) + Excel export. Depends on: NIGHT-01. Test: balance equals the list column.

### DAY-03 — Robustness touches (1 h)
Session query refetch on focus (B3), sticky scan focus on tablets, sound mute toggle in the user menu. Test: restart the API with the app open → menu comes back on its own.

### DAY-04 — Dashboard first cut (2 h)
If you want something visible before NIGHT-03: 6 KPI cards + alerts list. Depends on: none (API queries exist for stock; sales sums to add).

### DAY-05 — Users' quick fixes from your tests (1–2 h)
Reserved slot for what you find while testing NIGHT-01.

### DAY-06 — Playwright for reception (1 h)
E2E: open `BC-…` → scan GS1 → validate → stock increased. Test: `pnpm test:e2e` green.

### Phase 2 (unchanged)
WooCommerce integration (designed in ARCHITECTURE §5), shipping & carriers, advanced returns, analytic reports, warehouse PWA, UBL export for the DGI.

## 5. Resume

Commands (PowerShell, from the repository root):

```powershell
ssh -N -L 15432:localhost:5432 nocido
```
(keep this window open — the tunnel to the VPS dev database)

```powershell
cd backend; dotnet tool restore; dotnet run --project tools/MedicalDentaire.DbTool -- seed
```
(applies migrations + idempotent demo data; secrets come from `dotnet user-secrets`, already set on this machine)

```powershell
dotnet run --project backend/src/MedicalDentaire.Api --launch-profile http
```
(API on http://localhost:5080, docs on /scalar)

```powershell
pnpm --dir frontend dev
```
(web on http://localhost:3000)

```powershell
cd backend; dotnet test --solution MedicalDentaire.slnx
```

```powershell
cd frontend; pnpm typecheck; pnpm check:messages; pnpm lint; pnpm test:e2e
```

Read first: this file → `docs/ARCHITECTURE.md` §7–8 → `docs/DATA_MODEL.md` → the module you resume (`backend/src/MedicalDentaire.Application/<Module>`, `frontend/src/app/[locale]/(app)/<module>`). Shared frontend building blocks: `components/data/data-table.tsx`, `components/documents/lines-editor.tsx`, `components/documents/document-list.tsx`, `components/scan/scan-input.tsx`, `components/stock/*`, `lib/api-client.ts`. Translations are added by merging into `frontend/messages/{fr,ar,en}.json` (keys must stay identical, checked by `pnpm check:messages`).
