# Architecture

MedicalDentaire is a web ERP for B2B distribution of medical and dental products. The ERP is the single source of truth for products, prices, stock, sales and invoices; the WooCommerce shop is a sales channel that receives catalogue and stock from the ERP and sends its orders back.

## 1. Overview

```
 Browser (Next.js app, /fr /ar /en)
   │  same-origin /api/*  (httpOnly cookies)
   ▼
 Next.js 16 (App Router)  ── rewrite /api/* ──►  ASP.NET Core API (.NET 10)
                                                   │
                                                   ├─ PostgreSQL (EF Core, one DB, TenantId on every row)
                                                   ├─ Background workers (outbox dispatcher, Woo polling, daily jobs)
                                                   └─ WooCommerce REST v3  ◄── webhooks (order.created / order.updated)
```

## 2. Repository layout

```
MedicalDentaire/
  backend/
    MedicalDentaire.slnx
    Directory.Build.props / Directory.Packages.props / global.json
    src/
      MedicalDentaire.Domain/          entities, value objects, domain rules, no dependencies
      MedicalDentaire.Application/     commands, queries, handlers, validators, DTOs, abstractions
      MedicalDentaire.Infrastructure/  EF Core, Identity, JWT, PDF, storage, WooCommerce client, jobs
      MedicalDentaire.Api/             Minimal API endpoints, auth policies, error handling, hosting
    tools/MedicalDentaire.DbTool/      migrations + demo seed (console)
    tests/
      MedicalDentaire.UnitTests/        domain + architecture tests
      MedicalDentaire.IntegrationTests/ API + DB (WebApplicationFactory, Postgres)
  frontend/                          Next.js app (pnpm)
  docs/
  docker-compose.dev.yml / docker-compose.prod.yml
  .env.example
```

## 3. Backend

### Modular monolith
Each business module (Catalog, Partners, Purchasing, Stock, Sales, Documents, WooCommerce, Settings, Identity) is a folder in each layer (`Domain/Stock`, `Application/Stock`, `Api/Endpoints/Stock`). Modules talk through application services or domain events, never by reaching into another module's tables from an endpoint. Splitting into separate projects later stays possible because folders follow the same boundaries.

### Light CQRS without MediatR
- `ICommand<TResult>` / `ICommandHandler<TCommand, TResult>` and `IQuery<TResult>` / `IQueryHandler<TQuery, TResult>`, resolved by a small `IDispatcher` (handlers registered by assembly scanning).
- Cross-cutting concerns are **decorators** around handlers: logging → validation (FluentValidation) → transaction (commands only; joins an outer transaction).
- Commands load aggregates through the write `DbContext`, call domain methods, save.
- Queries use a read context where every set is `AsNoTracking()` and project straight to DTOs (`Select(...)`). Mapping is manual; Mapperly only if a mapping becomes repetitive.
- Domain events raised by aggregates are dispatched in `SaveChangesAsync` (in-process) and can write outbox messages in the same transaction.

### Multi-tenancy
- Shared database, shared schema, `TenantId` column on every tenant-owned table (`ITenantOwned`).
- EF Core 10 **named query filter** `"Tenant"` applied by reflection to every `ITenantOwned` entity; with no tenant the filter matches nothing (fail closed). Soft-delete uses a second named filter so each can be disabled independently.
- `TenantId` is **stamped automatically** in `SaveChanges` for new entities, and a modified `TenantId` throws.
- Resolution: the JWT `tenant_id` claim is authoritative for authenticated requests. The subdomain (`amine.medicaldentaire.ma`) is used at login to pick the tenant and later for SaaS routing; a mismatch between subdomain and claim is rejected. Background jobs enter a tenant explicitly (`ITenantScope.Enter(tenantId)`) and loop over tenants.
- Architecture test forbids `IgnoreQueryFilters()` outside an allow-list.
- Phase 3 (SaaS) adds plans/limits on top of `Tenant`; nothing else changes.

### Auth and permissions
- **ASP.NET Core Identity Core** (`AddIdentityCore<User>` with `Guid` keys, no cookie UI): password hashing (PBKDF2), lockout, password policy, security stamp.
- JWT access token (15 min) + opaque refresh token (14 days) stored hashed, single-use with rotation and reuse detection (reuse → all sessions of the user revoked). Tokens travel in **httpOnly, Secure, SameSite=Lax cookies**; a `Bearer` header is also accepted (tests, future mobile).
- Permissions are code constants `Module.Action` (`Stock.Adjust`, `Purchasing.ReceiveWithoutOrder`, `Sales.InvoiceIssue`…). Roles are tenant data (`RolePermission`). Permissions are put in the access token at login.
- Every endpoint declares `.RequirePermission(Permissions.Stock.Adjust)`; a dynamic policy provider builds the policy, the handler reads claims only (no DB hit). An architecture test fails if an endpoint has no permission and isn't explicitly `AllowAnonymous`.
- Users: email is globally unique and a user belongs to one tenant (simplest for SaaS sign-in; multi-tenant users can be added later).
- Rate limiting on login/refresh.

### Errors, validation, paging
- Domain errors are exceptions (`DomainException`, `NotFoundException`, `ConflictException`); a global `IExceptionHandler` maps them (and Postgres unique/FK violations) to RFC 7807 ProblemDetails with a stable `code`, field errors and `traceId`.
- Paging: `PagedResult<T>` with `page`, `pageSize` (max 200), whitelisted `sortBy`/`sortDir`, typed filters per list, plus a free-text `q`.

### Audit
SaveChanges interceptor writes one `AuditLog` row per changed entity (before/after JSON, secrets redacted, user, IP, user agent) in the same transaction. Sensitive actions (receipt validation, invoice issue, stock adjustment, permission change, connector change) also write explicit audit events.

### Stock engine
- `StockMovement` is insert-only; `StockBalance` is updated in the same transaction (`SELECT … FOR UPDATE` on the balance rows) so reads are fast and consistent. A rebuild job can recompute balances from movements.
- **CUMP is per tenant and per variant** (not per warehouse): simpler and standard for a single legal entity; transfers don't change cost. Noted here as a decision.
- FEFO and the expired-lot block are domain rules, not UI rules.

### Documents (PDF)
- **QuestPDF** with embedded IBM Plex Sans + IBM Plex Sans Arabic, `ContentFromRightToLeft()` for Arabic, bilingual layout option.
- Amount in words in French and Arabic (own implementation, dirhams + centimes).
- Licence note: QuestPDF Community licence is free under 1 M USD annual revenue; above that (the client, or the future SaaS operator) a Professional licence is required. To confirm with the client.
- E-invoicing: invoices carry a UUID, totals by VAT rate, and buyer/seller identifiers so a UBL 2.1 XML can be produced for the DGI. Submission is out of scope for now.

### Background work
`BackgroundService` + Cronos (no Hangfire for now: one less dependency and DB schema; the outbox table already gives persistence and retries). Workers: outbox dispatcher (every few seconds), Woo inbox processor, Woo catch-up polling (every 10 min), daily expiry and stock alerts. Hangfire can replace this later if a dashboard is needed.

### Other choices
- Logging: Serilog, compact JSON to console (+ rolling file in dev), request logging with tenant and user enrichment.
- Storage: `IFileStorage` with a local-disk adapter (S3-compatible later).
- Secrets: `dotnet user-secrets` in dev, environment variables in prod. Woo keys are encrypted with ASP.NET Data Protection (keys persisted in DB).
- IDs: `Guid.CreateVersion7()`. Naming: snake_case (EFCore.NamingConventions).
- Tests: xUnit v3, FluentAssertions 7.x (v8 is commercial), NSubstitute; integration tests on a throwaway schema of the dev database (no Docker locally), Testcontainers when Docker is available (CI).

## 4. Frontend

- Next.js 16 App Router, TypeScript strict (`noUncheckedIndexedAccess`), pnpm.
- Routing `src/app/[locale]/(auth|app)/…`; `proxy.ts` (Next 16 middleware) handles locale prefix and the session redirect.
- **Data access**: the browser calls the API **same-origin** through a Next rewrite `/api/* → API_URL`, so httpOnly cookies flow without CORS. TanStack Query for all reads/writes on the client (query keys per module, `queryOptions` factories); a small `apiClient` (fetch) handles JSON, ProblemDetails → typed `ApiError`, and one silent refresh on 401. Server components may prefetch with the same query options and `HydrationBoundary`.
- Tables: TanStack Table v9 wrapper with server-side pagination/sort/filter stored in the URL.
- Forms: React Hook Form + Zod 4; Zod schemas mirror the API validators; server field errors are mapped back onto the form.
- i18n: next-intl 4, typed messages, `fr` default, `localePrefix: 'always'`, key-parity check script in CI. User language saved in the profile and applied at login.
- Theme: static OKLCH tokens (see DESIGN_SYSTEM.md), next-themes light/dark/system.
- Scanning: `useScanner` (HID keyboard wedge: chars < 35 ms apart ending with Enter, ignores focused text inputs except the scan field), `useCameraScanner` (BarcodeDetector → zxing fallback), `parseGs1()` for (01) GTIN, (10) lot, (17) expiry, (21) serial.

## 5. WooCommerce flows

### ERP → Woo
1. A business transaction (receipt validated, delivery, adjustment, price change, product edit) writes an `OutboxMessage` in the same DB transaction.
2. The dispatcher coalesces messages per store and variant (only the latest stock value matters) and calls Woo REST v3 **batch** endpoints (`products/batch`, `products/{id}/variations/batch`, max 100 items).
3. Stock pushed = Σ available (on hand − reserved) over the warehouses linked to that store. `manage_stock = true` on Woo; manual edits in Woo are overwritten on the next push.
4. Prices: ERP price list of the store, HT → TTC if the store is in TTC mode (default), rounded to 2 decimals.
5. Failures: exponential backoff (1 min → 2 → 4 … max 6 h), status `Failed` after N attempts, visible in the Sync log with a retry button.

### Woo → ERP
1. Webhook `order.created` / `order.updated` → signature checked (`X-WC-Webhook-Signature`, HMAC-SHA256 base64 of the raw body) → stored in `InboxMessage` with idempotency key `storeId:orderId:date_modified` (duplicate → 200, ignored) → 200 returned immediately.
2. The inbox processor creates or updates the ERP sales order (channel WooCommerce), matches the customer by email then phone (creates an `Individual` customer otherwise), maps lines by SKU, converts TTC lines to HT + VAT and puts any rounding gap on a traced `RoundingAdjustment` so the ERP total equals the Woo total exactly.
3. Confirmed order → stock reserved → outbox pushes the new available stock to **all** stores.
4. Catch-up polling every 10 min (`orders?modified_after=LastPolledAt`) goes through the same inbox, so missed webhooks are recovered without duplicates.

### Status mapping
| Woo | ERP | Effect |
|---|---|---|
| pending, on-hold | Draft | no reservation |
| processing | Confirmed | reserve stock |
| (ERP) Preparing / Shipped | → Woo `processing` + note / `completed` on Delivered | |
| completed | Delivered | |
| cancelled, failed | Cancelled | release reservation |
| refunded | Refunded | credit note proposed (not automatic) |

## 6. Environments

- **Dev**: API and web run locally; PostgreSQL is on the VPS (`medicaldentaire_dev`, dedicated owner without superuser rights), reached through an SSH tunnel (`localhost:15432 → VPS:5432`). Migrations and demo seed only ever target `medicaldentaire_dev`.
- **Recette**: `docker-compose.prod.yml` deployed to `/opt/medicaldentaire` on the VPS by `deploy/deploy.sh`, database `medicaldentaire_recette` (see `docs/DEPLOY.md`). Production will reuse it with a `medicaldentaire_prod` database.

## 7. Reuse map

The generic technical base is copied from two internal projects (backend base, frontend base), renamed to `MedicalDentaire`, with no business code, no origin names, no secrets and no git history.

### Backend

| Copied as is (renamed) | Adapted | New |
|---|---|---|
| `Directory.Build.props`, `Directory.Packages.props`, `global.json`, slnx layout | MediatR handlers/behaviours → own dispatcher + decorators | Tenant stamping on SaveChanges, soft-delete filter |
| Tenant named filter + fail-closed + `IgnoreQueryFilters` architecture test | Custom BCrypt user store → **ASP.NET Identity Core** (JWT/refresh code kept) | Subdomain/claim consistency check |
| JWT service, hashed single-use refresh tokens with atomic rotation, cookie + Bearer auth | String cuid IDs → `Guid` v7 | Endpoint-must-have-permission architecture test |
| Permission policy provider, `.RequirePermission()`, ProblemDetails 401/403 | DB-stored permission catalogue → code constants (roles stay data) | QuestPDF templates (replaces SkiaSharp writer) |
| Audit interceptor + `IAuditTrail` | Prisma naming / PG enums / baseline SQL → snake_case + string enums, fresh migrations | Outbox / inbox, WooCommerce client |
| Global exception handler + Postgres violation mapping | Error envelope → plain ProblemDetails | Stock engine, barcodes, EAN-13/GS1 |
| Paging helpers, Serilog setup, rate limiting, startup secret checks | Jobs base (BackgroundService + Cronos) without school jobs | Data Protection for connector secrets |
| `IFileStorage` + local adapter, Dockerfile (multi-stage, non-root) | Integration test fixture → dev-DB throwaway schema or Testcontainers | |

Not copied: all school modules and endpoints, school-specific access rules, SMS provider, cloud storage adapter, legacy migration code, seed data, origin domain names, email addresses, network settings.

### Frontend

| Copied as is (renamed) | Adapted | New |
|---|---|---|
| `components/ui` (22 shadcn components), `components.json`, strict tsconfig, ESLint config | App shell (sidebar rail + sheet + topbar) without the mobile floating action, origin brand removed | Global search (`Ctrl/⌘+K`), breadcrumbs |
| Data table (server-side, URL state, debounce, TanStack Table v9) | `globals.css`: hex → static OKLCH tokens, real `.dark` palette; runtime per-tenant theming removed | Fonts (IBM Plex Sans / Arabic / Mono via `next/font`) |
| next-intl setup (routing, navigation, per-route message namespaces, key-parity script), `dir` handling | `proxy.ts` and `http.ts` without the shared business package; server-only fetch → same-origin `apiClient` + **TanStack Query** (prompt requires client fetching) | Missing shadcn parts: alert-dialog, breadcrumb, date-picker, progress, pagination, chart, radio-group, accordion |
| Theme provider, locale switcher, theme toggle, page header, form helpers, hooks | Remaining physical classes (ml-/pl-/left-…) → logical; theme `system` enabled | Scanner hooks, GS1 parser, Web Audio feedback, label printing |
| Sidebar preferences in cookies, permission-filtered config-driven nav | Messages: only generic keys kept, rewritten for the ERP | Status badge map, KPI cards with Recharts |

Not copied: every delivery feature, delivery route groups, actions/API modules, brand assets, sounds, example env/deploy files, notes files.

## 8. Decisions log

| # | Decision | Why |
|---|---|---|
| D1 | No MediatR / AutoMapper: own dispatcher, manual mapping | Licensing, imposed by spec |
| D2 | Identity Core + own JWT/refresh | Imposed Identity, reuse proven token code |
| D3 | Tokens in httpOnly cookies, same-origin `/api` rewrite | No token in JS, no CORS |
| D4 | Email globally unique, one tenant per user | Simple SaaS login |
| D5 | Guid v7 keys + separate document numbers | Index-friendly, no enumeration |
| D6 | Stock = immutable movements + transactional balance projection | Traceability + fast reads |
| D7 | CUMP per tenant per variant | Single legal entity, standard practice |
| D8 | BackgroundService + Cronos + outbox (no Hangfire yet) | Fewer moving parts |
| D9 | Tracking (lots/expiry/serials) on by default | Medical traceability |
| D10 | ERP prices HT; Woo display mode TTC (default) / HT per store; rounding gap traced | Client answer |
| D11 | `primary-strong` (#0B7A5E) for text-bearing green surfaces | #0E8F6E + white text = 4.06:1 < AA |
| D12 | Dev DB on VPS through SSH tunnel; docker-compose written for deployment only | No Docker on the dev machine |
| D13 | Stock module built before Purchasing | Receipts need the movement engine |
| D14 | Integration tests on a throwaway schema in the dev DB when Docker is absent | No local Docker |
| D15 | WooCommerce integration moved to Phase 2 (designed here, not built) | Client scope change |
| D16 | Customer and Supplier are separate tables; Contact/Address point to one of them (check constraint) | Client data model |
| D17 | One `StockMovement` row per transfer with From/To locations | Client data model |
| D18 | Phase 1 adds cash registers, sessions and a simple POS | Client scope change |
| D19 | TanStack Table v8 (not v9) and an in-house data table instead of the copied one | v8 API is stable and documented; the copied table was tied to the origin project |
| D20 | Refresh tokens are opaque, hashed, single-use (atomic delete); a replayed token simply fails | Simple and race-safe; no token-family tracking needed for now |
| D21 | Non-secret `md_session` cookie marks "a refreshable session exists" | The proxy can tell an expired 15-min access token (refresh client-side) from no session (login page) |
| D22 | `--primary` token = AA-safe #0B7A5E (buttons, links); `--brand` = #0E8F6E (accents, focus, charts) | Maps the contrast decision onto shadcn token names |
| D23 | Login lands in the user's saved language; the language switcher saves the new choice | Preference per user, as required |
| D24 | The Application layer references Npgsql (ILIKE, row locks with FOR UPDATE) | PostgreSQL is a fixed choice; avoids a leaky repository layer |
| D25 | Guid primary keys are declared "never generated by the store" | A new child added to a tracked parent is then inserted, not wrongly updated |
| D26 | A draft invoice has a provisional number `PROV-xxxx`; the legal gapless `FA-YYYY-nnnnn` is taken when it is issued | No gap in legal numbering even when drafts are deleted |
| D27 | Stock reservations are allocated FEFO per stock level at order confirmation; a delivery consumes them first, and the picker may take another lot | Reserved stock is never counted twice, picking follows reality |
| D28 | A credit note reduces the invoice balance; any excess stays as a customer credit to refund | Matches Moroccan practice (avoir imputé ou remboursé) |
| D29 | Counter sale (POS) = order (channel POS) + delivery (movement PosSale) + issued invoice + payments, in one transaction; anonymous customer `COMPTOIR` | Same traceability as any sale (lots, recall, DGI) |
| D30 | One open cash session per register (partial unique index); cash payments are linked to the open session | Drawer reconciliation |
| D31 | Auth rate limit configurable (`RateLimit:AuthPerMinute`, default 20) | Integration tests log in many times |
| D32 | Demo data is seeded through the real command handlers (orders, receipts, sales) | Demo stock carries real lots, expiries, serials and average costs |
| D33 | A location still holding stock cannot be removed | No orphan stock |
| D34 | The session query retries transient failures (5xx/network) for about a minute and refetches on focus while in error; the sidebar shows loading/error states | A booting API answers 500 longer than 3 quick retries: the menu stayed empty |
| D35 | Delivery validation after an incomplete scan picking delivers only the picked quantities (after confirmation); without any scan, the proposal is delivered as is | Follows what physically left; paper-based picking still possible |
| D36 | "Facturer" on an order invoices all its validated, not yet invoiced delivery notes in one invoice | One click for the common case; several deliveries can still be grouped from the API |
| D37 | The POS sends the unit price shown on screen; walk-in customer = variant base sale price, a chosen customer = its price list | The price displayed is the price charged |
| D38 | Payments from the UI send explicit allocations (prefilled oldest first, editable); any remainder stays as an advance | The user sees and controls the allocation |
| D39 | Card spacing tokens `--card-px/py/gap` defined globally (1.25rem / 1.25rem / 1rem) | They were undefined: cards had no inner padding |
| D40 | Serial-tracked items sold at the POS leave from the location of each scanned serial (delivery lines rebuilt per serial) | The FEFO proposal cannot know which unit the cashier holds |
| D41 | A cash register has at most one open session: checked when opening (`CASH_SESSION_OPEN`, 409) and guarded by a partial unique index on `cash_sessions (tenant_id, cash_register_id) WHERE status = 'Open'`, whose violation maps to the same code | Two parallel sessions would split the drawer's cash and make the closing count meaningless |
| D42 | AI assistant (ASSISTANT-01, Phase 2) reuses the separate assistant service already running for other projects instead of code inside this API. Analysis: (1) standalone .NET service, same origin under `/api/assistant/`, non-streaming JSON answers; (2) Anthropic model via SDK, cached system prompt, key only in that service's env; (3) knowledge = static markdown guides in the prompt (no RAG/embeddings) → our `docs/knowledge/`; (4) live data through read-only GET tools called with the user's own token, so tenant scoping and permissions apply; (5) tool list filtered by the user's real permissions from `/auth/me`; (6) answers in the user's language (FR/AR/EN, darija tolerated); (7) runtime flags `ASSISTANT_ENABLED/HOSTS/ALLOWED_EMAILS`; (8) per-user and per-tenant cost ceilings (429 when exceeded); (9) conversations and traces persisted (cost, tools, feedback), soft delete; (10) to do here: a new pack (prompt, guides, tools, evals) + copy of the front widget | Proven in production elsewhere; keeps LLM keys and cost control out of the ERP |
| D43 | Printed documents: `GET /api/documents/{type}/{id}/pdf?lang=` (`fr`, `ar` or `ar-fr`) (one route per type, each with the view permission of that document; `inline` with the number as file name). One QuestPDF A4 template (`Infrastructure/Pdf/DocumentRenderer`) fed by a projection (`GetDocumentPdf`, AsNoTracking); totals are the stored ones, VAT per rate summed from the stored lines. `ar` = right-to-left layout, `ar-fr` = French layout with bilingual labels. Font IBM Plex Sans Arabic (OFL, embedded resource, covers Latin and Arabic); Western digits, fr-MA numbers (`1 234,50`, no-break space so bidi keeps them whole), data wrapped in bidi isolates. Printed labels live with the template, not in the UI catalogues. Amount in words FR/AR in `AmountInWords`. Delivery notes are printed without prices, with lot, expiry and serials | Legal documents must match the database exactly and print the same whatever the browser; the front only fetches a blob and opens it |
| D44 | Purchasing and POS printouts on the same endpoint: `purchase-order` (Purchasing.View, priced, supplier block), `goods-receipt` (Purchasing.View, no prices: ordered vs received, rejected, discrepancy, lot/expiry/serials, carrier and receiver signatures), `pos-ticket` (Cash.Pos, only invoices of POS orders). The ticket is an 80 mm QuestPDF continuous page (height follows content), FR/AR; the till passes `?tendered=` right after the sale to print the change (since D49 the tendered amount is also stored, so a reprint shows the same change). Company logo stays in the existing file storage (`StoredFile` + `company_profiles.logo_file_id`), set only through `POST/DELETE /api/settings/company/logo` (PNG/JPEG checked by magic bytes, ≤ 500 KB; the profile form no longer writes it); share capital = `company_profiles.share_capital` (`numeric(18,2)`, optional), printed as "Capital : 100 000,00 DH" in the legal footer of every page and of the ticket. Location labels: `POST /api/stock/warehouses/{id}/location-labels` (Stock.View), Code-128 forced on the location code alone (what the count screen matches) | One template and one permission model for all printouts; no new storage mechanism; a thermal printer prints the PDF as is |
| D45 | Dashboard: one `GET /api/dashboard` (`Dashboard.View`, already in the catalogue and its UI labels; now granted to every demo role template, Warehouse and Cashier included). Each section is returned only if the user also holds the module view permission (else `null`): sales = `Sales.View`; margin = `Sales.View` + `Stock.ViewValuation` (it reveals purchase costs); stock alerts/expiries = `Stock.View`, stock value = `Stock.ViewValuation`; receivables/payables = `Payments.View`; pending receipts = `Purchasing.View`; open cash sessions = `Cash.View`. All figures are SQL aggregates (GROUP BY/SUM/COUNT, top-10 lists). Revenue = issued invoices (Issued/PartiallyPaid/Paid) − issued credit notes, HT, by `document_date`; comparisons are same-to-date (yesterday, 1st→same day of previous month clamped, 1 Jan→same day of previous year). COGS = Σ quantity × `stock_movements.unit_cost` (CUMP frozen at exit) on Delivery + PosSale − CustomerReturn, by `occurred_at`. Known approximations: revenue dated by invoice vs cost dated by stock exit; invoices without delivery carry no cost; top products from invoice lines only (credit notes not netted per product); business "today" = UTC date like the rest of the API. Front: Recharts with `var(--chart-n)` colours, time axis reversed and value axis on the right in `ar`; amounts shown as `{amount} DH` (`درهم` in ar) through the `dashboard.money` message | One round trip for the home page; the permission model stays the module one, so the dashboard never shows what the module screens would refuse |
| D46 | Purchasing/stock fixes: (a) a damaged / non-compliant receipt line can be saved without its reason; the reason is enforced when the receipt is validated (`DISCREPANCY_REASON_REQUIRED`). (b) `POST /purchasing/receipts` for an order locks the order row and returns its existing draft receipt instead of creating a second one. (c) CUMP reads stock levels already touched in the same posting from the change tracker, so several lines/lots of one variant in a receipt are averaged in sequence. (d) Transfers may stay inside one warehouse; only origin location = destination location is refused (`SAME_LOCATION`). (e) Inventory counts: the opening snapshot only lists the lines; at validation the expected quantity is recomputed from the current book (snapshot + movements posted during the count), a lot number unknown to the book expects 0. (f) `GET /stock/serials?variantId&locationId&lotId` (`Stock.View`) lists in-stock serials, used by the supplier return dialog | (a) the reason field only appears once the discrepancy is stored; (e) a movement during the count was otherwise posted twice (movement + inventory loss); the counter must count a location after its movements |
| D47 | Sales order "Solder" = new terminal status `SalesOrderStatus.Closed` (enum stored as text: no migration), reached by `POST /sales/orders/{id}/close` (`Sales.ManageOrders`, same as cancel) from `PartiallyDelivered` only. Closing and cancelling share one step: release every active reservation of the order lines and cancel the order's draft delivery notes; both are audited (`SalesOrderClosed` with the abandoned quantities, `SalesOrderCancelled` with the cancelled notes). `RefreshStatus` leaves a Closed order alone, so invoicing what was delivered afterwards keeps it Closed. Also: an invoice's due date taken from the payment terms is recomputed from the issue date at issue; a due date typed on the draft (different from the terms) is kept | Reusing Delivered/Invoiced would be overwritten by `RefreshStatus` and would lie about undelivered lines; "Clôturée" is already the label of the shared `Closed` status |
| D48 | Quote expiry is computed, not stored by a job: a `Sent` quote whose `valid_until` < today (UTC date) is shown and filtered as `Expired` (list, detail, `status=Expired` filter; `status=Sent` excludes them). Accepting or converting it is refused (`QUOTE_EXPIRED`); "Prolonger" = edit the validity date and save (Expired stays editable, a stored `Expired` moves back to `Sent` once the date is in the future). Accepted quotes are not affected by their date | Always exact without a scheduler; refusing rather than warning avoids converting stale prices silently, and extending is an explicit, visible decision |
| D49 | Payments: (a) a POS sale attaches every payment to its cash session whatever the method; only cash creates a drawer movement, so expected cash is unchanged while the session's totals by method show all takings. (b) `POST /payments/{id}/allocate` applies the unallocated rest of a payment to open invoices of the same partner (audited `PaymentAllocated`). (c) Cancel and allocate are mapped with `Payments.View` and the handler requires `Payments.Collect` for an incoming payment, `Payments.Disburse` for an outgoing one. (d) Only a cash payment of a closed session is not cancellable (`PAYMENT_SESSION_CLOSED`: its reversal would hit a counted drawer); card/cheque/transfer ones are. (e) `sales_orders.amount_received` (nullable) stores what the customer handed over at the counter; the ticket uses `?tendered=` else this value, so a reprint shows the same received/change | The endpoint cannot know the direction before loading the payment; storing the tendered amount on the POS order keeps the legal invoice untouched |
| D50 | Partner account statement (`GET /partners/{customers\|suppliers}/{id}/statement?from&to`, `/statement/xlsx`, `/documents/{customer\|supplier}-statement/{id}/pdf`; `Partners.View` + `Payments.View`) is computed on the fly with the exact definition of the list balance. Customer: + issued invoices (TTC, at `document_date`), − issued credit notes for the part applied to their invoice (`refunded_amount`, at `document_date`), − payments (at `payment_date`). Supplier: + validated supplier invoices, − payments. A cancelled payment is shown at its date and reversed at its cancellation date (`updated_at`, never earlier than the payment date), net zero. Opening balance = sum of movements before `from`; closing = opening + movements up to `to`, so a statement ending today equals the list balance. Supplier returns carry no amount and are not listed. Defaults: `from` = 1 January of `to`'s year, `to` = today (UTC) | No ledger table to keep in sync; one definition shared by list, screen, Excel and PDF guarantees the statement and the list never disagree |
| D51 | Counter sale performance: `PosSale` no longer dispatches the back-office commands one by one (each saved and rebuilt its screen DTO). It calls the internal steps of `QuoteAndOrderHandlers` / `DeliveryHandlers` / `InvoicingHandlers` / `PaymentHandlers` (registered also as concrete types) on the tracked documents, in one unit of work with one final save; the input rules of those commands are repeated in `PosSaleValidator`. A POS order is confirmed without reservation (the exit re-checks free stock under `FOR UPDATE`). `NumberSequence` no longer flushes inside a transaction (the row lock holds until commit). Customer price list and payment terms are memoised per request; the cart is priced in one query; a stock posting loads its variants and lots once. Result: 88 → 18 SQL round-trips for a 2-line sale. |
| D52 | Translatable errors (B13): a 400 `VALIDATION_FAILED` keeps `errors` (field → English messages) and adds `errorCodes` (field → `[{ code, params }]`). Business rules carry their own code (`ICE_FORMAT`, `DUE_BEFORE_DOCUMENT_DATE`…, `ValidationCodes`); built-in rules map to generic ones (`REQUIRED`, `MAX_LENGTH{max}`, `MUST_BE_AT_LEAST{value}`, `OUT_OF_RANGE{from,to}`, `INVALID_EMAIL`, `INVALID_FORMAT`, `INVALID_VALUE`…). `DomainException` takes optional `params` returned as `params` (sku, lot, serial, number…). Product import rows return `{ row, code, params, message }` (`IMPORT_*`). Every command with input has a validator; max lengths follow the DB columns (documents notes 2000, other text 500). The endpoint test also fails on a write mapped with only `*.View` unless allow-listed (handler-checked) | The UI translates every message in FR/AR/EN; English text stays for API clients and logs; adding codes never breaks an older client |
| D54 | Direct PostgreSQL access from the dev machine is not possible (port 5432 closed on the VPS); the SSH tunnel with keep-alive stays. Opening 5432 to one IP with SSL is a VPS change left to the owner | The session must not change the VPS Postgres or firewall configuration |
| D53 | The 2026-12-02/03 autonomous session stopped at the end of Phase 1: Phase 2 lots (shipping, advanced returns, analytic reports, warehouse PWA, UBL) were not started; WooCommerce, SaaS and the assistant code were excluded | CLAUDE.md requires the user's validation between phases |
| D55 | Recette on the shared VPS (HOSTING-01), same method as the other projects: Compose under `/opt/medicaldentaire`, loopback ports 4131 (api) / 4133 (web), vhost `medicaldentaire-recette.conf` (one host: `/` web, `/api` api), certbot webroot, host PostgreSQL 17 with its own database and role. The API container uses the host network and binds `127.0.0.1`, so it uses the existing loopback rule of `pg_hba.conf`; a bridge network would need a new `pg_hba` line. Production cookies are `SameSite=Strict`. The API trusts `X-Forwarded-*` from loopback. The demo seed adds an Accounting role (matches the accountant guide) and refuses to run outside development without per-account passwords (`Seed__Passwords__<local part>`) | No change to PostgreSQL, the firewall or other vhosts. The auth rate limit sees the real client IP. No shared password on a server |
| D56 | DEC-01 Q1 — cost known after the receipt (supplier invoice at another price, discount credit note) goes through one service (`IPurchaseCostAdjuster`). Units of the receipt "still in stock" = min(quantity, receipt line accepted − returned, on hand of its lot (lot-tracked) or of the variant, variant on hand): the CUMP mixes receipts, so the oldest units are assumed sold first. New CUMP = (on hand × CUMP + in stock × unit difference) / on hand, floored at 0, 4 decimals; `StockAdjustment` = (after − before) × on hand; the rest (sold units, rounding) is recorded as a `PurchasePriceVariance` (traced, audited, listed in Achats → Écarts de prix d'achat). An invoice line without receipt line revalues nothing (all to variance). No accounting entry yet (Phase 2 export). | 2026-12-03 |
| D57 | DEC-01 Q1 — supplier credit note (`SupplierCreditNote`, prefix AVF, own sequence). Type Return: created from a supplier return (one per return while not cancelled, unique filtered index), lines locked to the return (same lots/serials, price only), validation validates the draft return (stock exit, needs `Purchasing.ManageReturns`); a credited price different from the receipt cost is a variance without CUMP change (goods already left). Type Discount: no stock movement, prefilled from a validated invoice at price 0; validation applies D56 with −net price. Draft → Validated / Cancelled. At validation the amount is allocated to the origin invoice (min of available and balance); the rest via « Affecter » (`SupplierCreditAllocation`). Permission `Purchasing.ManageInvoices` (create, validate, allocate), `Purchasing.View` to read/print. Supplier invoice balance = TTC − paid − credited; statement shows `SupplierCreditNote` at −TTC; supplier balance = due − outgoing advances − available supplier credit (closes B24). Gap: a refund of excess supplier credit by the supplier is not handled (credit stays available). | 2026-12-03 |
| D58 | DEC-01 Q3 — customer outstanding (encours) = max(0, balance of issued/partially paid invoices + uninvoiced order lines ((qty − invoiced) × unit TTC) for Confirmed/PartiallyDelivered/Delivered orders + (delivered − invoiced) × unit TTC for Closed orders − unallocated incoming payments − available credit notes). Order lines are the single source (delivery notes are part of them, draft invoices count only once issued). Credit limit 0 = no limit. `GET /sales/customers/{id}/credit` (Sales.View). | 2026-12-03 |
| D59 | DEC-01 Q3 — credit limit check amounts: order confirmation = order TTC; delivery validation = 0 (blocks only a customer already over the limit) and skipped when its order was confirmed with an override; invoice issue = the part not covered by order lines (lines without order line or priced above it), skipped when all its orders were overridden. Refusal `CREDIT_LIMIT_EXCEEDED` with params outstanding/amount/total/limit (2 decimals). `Sales.OverrideCreditLimit` (« Dérogation plafond », admin only in the demo) forces with a mandatory reason (≤ 300 chars), audited `CreditLimitOverridden`, stored on the order (`credit_override_reason`). The counter sale (POS) is not checked (paid on the spot). Optional body `{creditOverrideReason}` on confirm / validate / issue. | 2026-12-03 |
| D60 | DEC-01 Q2 — roles: Warehouse gets `Purchasing.ValidateReceipt`; new demo role StockManager (« Responsable stock », user stock@demo.ma) validates inventories and adjustments; new permission `Stock.ValidateAdjustment` (validate endpoint), `Stock.Adjust` only drafts. Customer credit notes: `Sales.CreditNote` drafts only; new `Sales.ValidateCreditNote` issues and allocates (Accounting, admin). The migration grants the new validation permissions to every existing role that held the old one, so existing tenants keep working. | 2026-12-03 |
| D61 | DEC-01 Q4 — customer credit note semantics changed: `AllocatedAmount` = applied to invoices (origin invoice at issue + later « Affecter », rows in `credit_note_allocations`), `RefundedAmount` = really paid back; Available = TTC − allocated − refunded. Data migration moves the old `refunded_amount` (which was the part applied to the origin invoice) into `allocated_amount` with one allocation row each. Customer statement shows credit notes at −TTC and refunds (outgoing customer payments) at +amount (`Refund`, `RefundCancellation`); customer balance = owed − incoming advances − available credit. | 2026-12-03 |
| D62 | DEC-01 Q4 — « Rembourser »: `POST /payments/refunds` (Payments.Disburse) creates an outgoing customer payment allocated to credit notes (`payment_allocations.credit_note_id`, exactly one target per allocation), from one credit note or the customer's available credit notes oldest first. Methods Cash / Cheque / Transfer (reference required for cheque and transfer). Cash needs the user's open cash session and records a `Refund` cash movement (out). Audited `CustomerRefunded`; cancelling the payment restores the credit. Refunds draw only on credit notes, not on unallocated advances (an advance is returned by a normal outgoing payment). | 2026-12-03 |
| D63 | Sign-in protection: Identity lockout per account 5 failures → 15 min, plus an in-memory per-IP throttle (`LoginThrottle`: 5 failures in 15 min → IP blocked 15 min, `429 TOO_MANY_ATTEMPTS`; settings `Auth:LoginFailuresPerIp`, `Auth:LoginBlockMinutes`). Environment `Recette` (env `APP_ENVIRONMENT`) is the only one where the seed may store passwords that skip the policy and re-apply passwords (`Seed:ResetPasswords`); the admin sign-in address is configurable (`Seed:AdminEmail`, recette: admin@gmail.com). Production has no setting to relax the policy and DbTool refuses `ResetPasswords` there | The owner wants a simple admin password on the public test server; the throttle limits guessing, production stays strict |
| D64 | LIV-01 — billable delivery fee = a service line on the customer invoice (qty 1, price = fee HT, VAT of the catalogue item chosen in the delivery settings, `invoice_lines.shipment_id`): added automatically to the invoice drafted from the shipment's delivery notes; when they are already invoiced, « Facturer les frais » creates a separate draft invoice with that line. No fee item configured → the fee is skipped at invoicing (never blocks it) and stays « à facturer » on the shipment. Not billable = cost only. Fee not credited automatically on a return. | 2026-12-03 |
| D65 | LIV-01 — domain events + transactional outbox: `AggregateRoot` raises events (`ShipmentCreated`, `ShipmentStatusChanged`, `CodRemittanceValidated`); `AppDbContext.SaveChangesAsync` serialises them into `outbox_messages` (type, jsonb payload, occurred_at, processed_at, attempts, error) in the same SaveChanges/transaction. No publisher yet: Phase 2 (WooCommerce sync, carrier webhooks) consumes it. | 2026-12-03 |
| D66 | LIV-01 — carriers behind `ICarrierAdapter` (create shipment, tracking, cancel) registered by key (`ICarrierAdapters`); only `manual` exists (typed tracking number, manual statuses). The domain stores only carrier id + tracking number. Handing a carrier shipment over (En cours) calls `CreateShipmentAsync`; « Actualiser le suivi » applies a reachable status (never Livrée/Retournée from an API for now). | 2026-12-03 |
| D67 | LIV-01 — shipment statuses À préparer → Prête → En cours → Livrée / Échec / Retournée, plus Annulée (before departure only); Échec → Prête (reprogrammer) or Retournée. Failure reason mandatory; history row per change. A delivery note travels in one active shipment (not cancelled/returned). Time slots fixed: Journée, Matin 9h-12h, Après-midi 14h-18h, Soir 18h-20h. | 2026-12-03 |
| D68 | LIV-01 — return to stock: `CustomerReturn` movements with the same lots/serials/locations as the delivery note; non-invoiced part: order line delivered qty reduced and stock re-reserved (FEFO) unless the order is closed/cancelled; delivery note status `Returned` (no longer invoiceable); invoiced part: one DRAFT credit note per invoice with Restock = false (goods already back), issued per DEC-01. Refused while a draft invoice holds those lines. | 2026-12-03 |
| D69 | LIV-01 — COD: default amount = open balance of the issued invoices of the shipment's BLs + uninvoiced delivered qty at order TTC + billable fee TTC not yet on an issued invoice (editable). Remittance per driver/carrier: line difference = remitted + carrier fee − expected, reason mandatory when ≠ 0; carrier fee default = shipment delivery fee + COD commission (max(min, fixed + % × collected)). Validation creates one customer payment per shipment of remitted + carrier fee (what the customer paid and we can trace; a shortfall stays due on the invoice), method = driver's cash/cheque or `CashOnDelivery` for carriers, allocated to the shipment's open invoices oldest first, rest = customer advance; cash into the chosen open session (movement « Collection ») or the existing rule. Carrier fees traced on the remittance only (accounting export Phase 2, to validate with the accountant). | 2026-12-03 |
| D70 | LIV-01 — permissions `Deliveries.View/Manage/Drive/Remit`; demo role `Driver` (« Livreur », livreur@demo.ma) has only `Deliveries.Drive` and sees/acts on its own shipments (handlers check `DriverId`, others → 404); return to stock also needs `Sales.Deliver`, fee invoicing `Sales.Invoice`, remittance validation `Payments.Collect`. Driver proof: receiver name + drawn signature (PNG) or photo, via the existing file storage. | 2026-12-03 |
| D71 | COMPTA-MA-01 — **Droit de timbre**: settings (enabled, default off; rate 0,25 %; rounding centime / dirham supérieur / dirham le plus proche; optional minimum; « ajouté au montant payé par le client », default yes — usual practice, kept as a setting because it is ambiguous). Applies to customer cash (`Cash`) collections recorded from Trésorerie → Paiements and from the POS; base = the payment amount (what is allocated to invoices or kept as advance); stored on the payment (`stamp_duty`, `stamp_duty_charged_to_customer`), never mixed with the allocation. On top: the drawer receives amount + duty (POS: the cash given must cover the allocated part + its duty; the allocated part is the largest amount whose amount + duty fits). Borne by the company: drawer receives the amount, the duty is an expense. Not applied to cash collected by drivers/carriers (remittance payments) — à valider. Shown on the payment detail, the POS screen/receipt and the ticket PDF; monthly « État du droit de timbre » (Excel). All values « à valider par le comptable » |
| D72 | COMPTA-MA-01 — **Law 69-21**: payment terms stay the partner's `PaymentTerm` (field « Condition de paiement »); without one, the due date = document date + `DefaultPaymentDays` (setting, default 60) for customer invoices (at draft and at issue) and supplier invoices; migration backfills posted invoices without due date (+60 days). Aged balance at an as-of date: balance = TTC − validated payments dated ≤ as-of − credit allocations dated ≤ as-of; days overdue = as-of − due date; buckets from a setting (default 30/60/90 → non échu, 1–30, 31–60, 61–90, > 90). Quarterly late-payment statement (suppliers): payments of the quarter made after the due date + parts still unpaid at quarter end past due; fine informative only (1st month % + next months %, settings default 3 / 0,85, months = ceil(days/30)) — à valider |
| D73 | COMPTA-MA-01 — **VAT**: setting `VatRegime` (Débits default / Encaissements) and `DeductibleVatOnPayment` (default on: deductible VAT in the month of payment). Collected: débits → issued invoices (+) and issued credit notes (−) dated in the period; encaissements → validated payments dated in the period, pro rata of the invoice they settle (tax_r = round2(amount × tax_r / TTC), first rate absorbs rounding; customer refunds of credit notes −; credit-note allocations are not cash and carry no VAT). Deductible: per payment (pro rata) when encaissements or deduction-on-payment, else per supplier invoice (+) / supplier credit note (−). « Relevé des déductions » export in the DGI column order (n° d'ordre, facture, date, désignation, fournisseur, IF, ICE, HT, taux, TVA, TTC, mode et date de paiement). Exports are French only (DGI documents) |
| D74 | COMPTA-MA-01 — **Period close** = one lock date per tenant (`accounting_settings.lock_date`, « clôturé jusqu'au »), history in `period_closures` (+ audit `PeriodClosed` / `PeriodReopened`). Close only moves the date forward (≤ today), permission `Accounting.ClosePeriod`; reopen = lock date moved back to the day before the chosen date, mandatory reason, permission `Settings.ReopenPeriod` (no demo role: administrators only). Enforced centrally: `Application/Accounting/PeriodLock` runs on every `SaveChangesAsync` (unit of work) over invoices, credit notes, supplier invoices/credit notes, payments, cash movements and COD remittances: a posted document dated ≤ lock date cannot be added, deleted or changed (stable error `PERIOD_CLOSED`, FR/AR/EN). Drafts are free (no accounting effect); settling a closed document from an open period (paid/credited/allocated/refunded amounts, payment status between issued/partly paid/paid) stays allowed |
| D75 | COMPTA-MA-01 — **Accounting entries (CGNC)** generated on the fly from posted documents (no stored ledger yet): sales VTE (D 3421 aux. client TTC / C 7111 HT, 7127 delivery fees / C 4455 TVA per rate; credit note reversed on 7111), purchases ACH (D 6111 / D 34552 per rate / C 4411 aux.; supplier credit note: returns 6111, discounts 6119), cash CAI (cash payments, cash-drawer expenses 6125, cash in/out via 5115), bank BQ (other means; carrier remittance D 5141 + D 6142 fees / C 3488 carrier transit; COD payments D 3488 / C 3421), OD (DEC-01 stock revaluation D 3111 / C 6114; the variance on goods already sold is already in 6111 through the supplier invoice). Stamp duty: C 4458 (and D 6167 when borne). Every account and journal code is a key of `account_mappings` (defaults seeded, editable, « à valider »); VAT keys per rate. Each piece is asserted balanced (Σ debit = Σ credit) before display/export, else `ENTRIES_UNBALANCED`. Cancelled payments are excluded (their cancellation is not dated, B24); cash-session differences have no entry yet |
| D76 | COMPTA-MA-01 — **DGI e-invoice readiness** (UBL 2.1 not implemented): checked against the invoice model, see DATA_MODEL §6b. Present: seller ICE/IF/RC/patente/CNSS/address/capital, buyer ICE/IF/RC/name/city, invoice number (gapless), issue date, due date (always, D72), currency (company `currency`), lines (description, quantity, unit price HT, discount, VAT rate, totals), VAT totals per rate, HT/TVA/TTC totals, credit note → original invoice link, payment means of the payments, invoice `uuid`, `dgi_status`, `dgi_reference`. Missing before UBL: invoice type code (380/381 is derivable but not stored), VAT category/exemption reason per line (0 % lines have no exemption code), unit of measure code (UN/ECE rec. 20) on lines, buyer structured address (street/postal code on the invoice — only the partner address book), seller/buyer country code fields, payment terms text and means code on the invoice, order reference (`customer reference`) on the invoice, stored UBL XML / signature / QR. To add in the DGI e-invoice lot |
| D77 | COMPTA-MA-01 — permissions `Accounting.View` (screens Comptabilité → Journaux comptables / TVA / Balance âgée / Retards de paiement / Droit de timbre and their exports), `Accounting.ClosePeriod`, `Settings.ReopenPeriod`; the « Accounting » demo role (compta@demo.ma) gets View + ClosePeriod; settings are edited with `Settings.Manage` (admin); the stamp-duty rule is readable with `Payments.View` (payment screen and POS preview) |

### Open points
- QuestPDF licence: Community licence used for now; **to validate with the client** (Professional licence required above 1 M USD revenue).
- WooCommerce catalogue import (Phase 2) to confirm with the client.
