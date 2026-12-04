# Roadmap

One ticket = one commit on `develop` (Conventional Commits). Progress and test instructions: `docs/PROGRESS.md`.

## Phase 0 — Foundations
| ID | Ticket |
|---|---|
| P0-01 | Monorepo skeleton, `.env.example`, README |
| P0-02 | Dev database on the VPS (dedicated role), SSH tunnel |
| P0-03 | Backend base: dispatcher + decorators, ProblemDetails, FluentValidation, Serilog, paging, health, OpenAPI |
| P0-04 | Multi-tenancy (claim, named filters, stamping, fail closed) |
| P0-05 | Auth: Identity Core + JWT access/refresh in cookies, permissions, seed |
| P0-06 | Audit log interceptor |
| P0-07 | Frontend shell, OKLCH tokens, light/dark/system, fonts |
| P0-08 | i18n FR/AR/EN + RTL |
| P0-09 | Frontend auth (login, refresh, guard, permission-aware nav) |
| P0-10 | docker-compose + Dockerfiles (written, not run), CI workflow |

## Phase 1 — MVP (execution order)
### 1. Reference data
P1-REF-01 Company profile (ICE, IF, RC, Patente, CNSS) · P1-REF-02 VAT rates, payment terms · P1-REF-03 Document sequences · P1-REF-04 Units, categories, brands · P1-REF-05 Users & roles screens · P1-REF-06 Demo seed

### 2. Products
P1-PRD-01 Products + variants (SKU, medical fields, tracking flags) · P1-PRD-02 Barcodes + internal EAN-13 · P1-PRD-03 Scan hooks (HID + camera) + GS1 parser · P1-PRD-04 Labels PDF (A4, thermal) + ZPL · P1-PRD-05 Excel import/export · P1-PRD-06 Global search

### 3. Partners
P1-PTN-01 Customers (types, price list by type) · P1-PTN-02 Suppliers · P1-PTN-03 Contacts & addresses · P1-PTN-04 Price lists + items

### 4. Stock engine
P1-STK-01 Warehouses & locations · P1-STK-02 Movements + levels + lots + serials + CUMP · P1-STK-03 Stock screens · P1-STK-04 Adjustments · P1-STK-05 Transfers · P1-STK-06 Inventory by scan · P1-STK-07 Alerts (low stock, expiry J-90/J-30/J-0) · P1-STK-08 Lot recall

### 5. Purchasing & receipt
P1-PUR-01 Purchase orders · P1-PUR-02 Goods receipt by scan (partial, discrepancies, lots, serials, location, CUMP) · P1-PUR-03 Receipt without order · P1-PUR-04 Supplier invoices · P1-PUR-05 Supplier returns

### 6. Sales
P1-SAL-01 Quotes · P1-SAL-02 Orders + reservation · P1-SAL-03 Delivery notes (lots/serials out, FEFO, partial) · P1-SAL-04 Invoices · P1-SAL-05 Credit notes · P1-SAL-06 Document conversion chain

### 7. Payments & cash
P1-PAY-01 Payments in/out + allocation · P1-PAY-02 Cash registers & sessions · P1-PAY-03 POS counter sale by scan

### 8. Documents & dashboard
P1-PDF-01 QuestPDF FR/AR templates for all documents (legal mentions, amount in words) · P1-DSH-01 Dashboard KPIs and alerts

## Phase 2
WooCommerce integration (connectors, outbox, product/price/stock push, webhooks with idempotency, polling, status mapping, sync log, optional initial import) · Shipping & carriers · advanced customer returns · analytic reports · warehouse PWA · UBL export for DGI.

### ASSISTANT-01 — In-app assistant (planned, not coded)
- Goal: onboarding, training and business questions ("how do I receive a lot?", "why is my CUMP 12,40?", "which lots expire this month?").
- Knowledge: `docs/knowledge/<lang>/` (product docs, one file per module + roles + FAQ) loaded as a cached system prompt; no RAG at first (the corpus fits in context), embeddings only if it outgrows it.
- Live data: read-only tools mapped to existing GET endpoints (stock levels, expiring lots, open invoices, pending receipts…), called with the user's own token, so tenant scoping and `.RequirePermission` apply unchanged; the tool list is filtered by the user's permissions (from `/auth/me`). Never writes.
- Language: answers in the user's UI language (FR / AR / EN), darija tolerated in input.
- Delivery: reuse the separate assistant service already used by other projects (new "medicaldentaire" pack: prompt, guides from `docs/knowledge`, tools, evals) behind `/api/assistant/` on the same origin; front widget + `/assistant` page copied and adapted; flags `ASSISTANT_ENABLED`, `ASSISTANT_HOSTS`, `ASSISTANT_ALLOWED_EMAILS`.
- Guardrails: per-user and per-tenant cost ceilings, persisted conversations and traces (cost, tools, feedback), sensitive fields excluded from tools, eval set per language before go-live.
- Depends on: KNOWLEDGE-01 (FR), then AR/EN translations of the knowledge base.
- Done when: evals ≥ 90 % in FR and AR on a fixed question set; a cashier never gets data outside their permissions.

### SAAS lots (from docs/SAAS_AUDIT.md)
Ordered by priority. Each lot brings the code back in line with ARCHITECTURE §0.

| ID | Lot | Scope | Depends on | Size |
|---|---|---|---|---|
| SAAS-01 | Sector templates as seed data | One JSON template per sector (9) pre-configuring categories, units, default tracking, variant attributes, vocabulary and site content; applied at tenant set-up and on sector change (suggestions only) | — | M |
| SAAS-02 | Sector-neutral texts and ERP branding | Neutral labels (contact form « Organisation », tagline), product « medical » card replaced by a generic regulatory / manufacturer section shown per sector, tenant brand colour in the ERP shell | SAAS-01 | S |
| SAAS-03 | E-mail and document templates and languages | Contact-request notification moved into the editable template catalog (FR / AR / EN), EN for e-mails and PDFs, default texts as seed data, localised label tokens | — | M |
| SAAS-04 | Configurable customer segments | Customer type enum replaced by a tenant reference list (seeded by sector template), price list per segment kept | SAAS-01 | M |
| SAAS-05 | Tenant feature flags | Per-tenant feature set (deliveries, POS, lots, serials, expiry, Morocco compliance, public site, accounting) enforced by an endpoint filter and in navigation; mapped to `PlanCode` | — | L |
| SAAS-06 | Country compliance pack | Morocco as a switchable pack: legal identifiers and validation, VAT rates, stamp duty, 69-21, CGNC, DGI fields, amount-in-words formula; tenant currency and time zone used everywhere (UI formatter, PDFs, tickets) | SAAS-05 | L |
| SAAS-07 | Expiry horizons and tracking defaults | Alert horizons (J-90 / J-30 / J-0 today) and default tracking of new products as tenant settings, prefilled by the sector template | SAAS-01 | S |
| SAAS-08 | Units and packagings | Packagings per variant (piece, box, carton, kg, litre) with conversion factors and their own barcodes; buy in one unit, stock in base unit, sell in another | — | L |
| SAAS-09 | Variant attributes and grids | Attribute definitions, size / colour grids, matrix generation of variants, attribute editing and filtering in the UI | SAAS-01 | L |
| SAAS-10 | Service products and kits | Product type (stocked / service / kit); services never reserved or shipped; kit components exploded at delivery and POS | SAAS-08 | M |
| SAAS-11 | Barcodes: supplier references, scale codes, extended GS1 | Supplier ↔ variant references, symbology choice, prefix-2 variable-weight / price parsing (separate from internal EAN prefix), GS1 AIs 30 / 37 / 310x / 392x / 240 | SAAS-08 | M |
| SAAS-12 | Stock rotation policy | FEFO or FIFO per product (default from sector template) in reservation, delivery proposal and POS | SAAS-01 | S |
| SAAS-13 | Collections and seasons | Collection / season reference data on products, filters and reports | SAAS-09 | M |
| SAAS-14 | Isolation and audit guards | Automated check on unfiltered tenant lookups, public files scoped to the host's tenant, decision on auditing exports / downloads | — | S |
| STORAGE-01 ✅ | File storage | `IFileStorage` (local, S3-ready), `file_objects` (category, owner, SHA-256, public / private, soft delete), tenant tree `tenants/{id}/…`, magic-byte checks (no SVG), EXIF removal, signed links, immutable archive of validated PDFs, exports purge, migration of existing files | — | L |
| BRAND-01 ✅ | Visual identity per use | 8 logo slots with fallbacks (main, vertical, dark, symbol, monochrome, favicon, app icons 180 / 512) used by site, sign-in, ERP shell, PDFs, tickets, browser tab, manifest | STORAGE-01 | M |
| SITE-02 ✅ | Public site from the catalogue | Categories « Visible sur le site », featured products (optional prices), managed services list, legal identifiers hidden by default | BRAND-01 | M |
| SEC-RLS ✅ | Database-level tenant isolation | PostgreSQL row-level security (FORCE) on every tenant table, application role without BYPASSRLS, tenant set per transaction by an EF interceptor, traced migration role, SECURITY DEFINER lookups, composite tenant foreign keys, unique indexes with tenant, token ↔ domain tenant check (D141–D146, DEPLOY §11) | — | L |

## Phase 3 — SaaS
Tenant sign-up, plans, limits, subscription billing, super-admin.
