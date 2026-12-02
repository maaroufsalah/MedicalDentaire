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

## Phase 3 — SaaS
Tenant sign-up, plans, limits, subscription billing, super-admin.
