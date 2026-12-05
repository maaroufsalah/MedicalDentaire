# Progress — handover document

This file is the single source for resuming work. Read it first, then `ARCHITECTURE.md` §8 (decisions) and `DATA_MODEL.md`.

## Lot SECURITY: CORE-03 + RLS (2026-12-05) — deployed `957149e` on altima.ma

- `feature/rls-isolation` merged into `develop` (`957149e`) after one full green run: **377 passed / 0 failed / 0 skipped**. Deployed, `/health` 200, 85 `tenant_isolation` policies on `medicaldentaire_recette`.
- **T2 fixed**: the immutability tests' raw SQL ran as the application role without a tenant, so row-level security hid the rows and nothing was updated; they now run as the owner role (bypasses RLS, triggers still refuse).
- **CORE-03 closed**: enforced by the database (composite `(tenant_id, id)` foreign keys + `WITH CHECK` policies); the API answers 404 `REFERENCE_NOT_FOUND` for a reference that is not present, and 404 for an unknown article on a document line. `TenantIsolationTests` re-enabled (176 calls on 179 core routes).
- Recette: role `medicaldentaire_recette_app` (no superuser, no BYPASSRLS) used by the API; owner `medicaldentaire_recette` now BYPASSRLS + statement logging, used only by the migrations. `DB_APP_USER` / `DB_APP_PASSWORD` added to `/opt/medicaldentaire/.env.prod` (previous file kept in `/opt/medicaldentaire/backups/env.prod.before-rls-20261205`).
- **Local `_dev`**: not migrated yet — run `dotnet run --project tools/MedicalDentaire.DbTool -- migrate` (user-secrets `ConnectionStrings:Migrations` = owner, `Default` = `_dev_app`).

## Lot TESTS + THEMES + RLS (2026-12-04) — deployed `18f299c` on altima.ma (RLS excluded)

- **State**: T1 fixed (`18f299c`), full suite on `develop` green: 368 passed / 0 failed / 1 skipped (CORE-03). Deployed `18f299c` on altima.ma (migrations `Palettes` + `CoreIntegrity`), `/health` 200. `feature/rls-isolation` pushed, NOT merged (§3 T2).
- **TEST-02** (merged `d3b211c`): 18 integration tests in `backend/tests/MedicalDentaire.IntegrationTests/Core/` (6 journeys, 7 concurrency — all passed without code change, 4 immutability API + raw SQL, 1 isolation over 176 of 179 core routes, skipped: CORE-03), migration `CoreIntegrity` (triggers freezing validated documents, closed sessions, payments, stock operations), CORE-02 fixed (D147), report `docs/tests/CORE_TESTS.md`, coverage script `backend/tools/coverage/core-coverage.ps1` (domain 93.2 % unit only; handlers not measured). Decisions renumbered D147–D148 at merge.
- **SEC-RLS** (branch only): FORCE RLS on 85 tables, app role without BYPASSRLS (`medicaldentaire_dev_app`, `medicaldentaire_test_app` created; owners got BYPASSRLS + statement logging), tenant per transaction (`set_config(...,true)` at transaction start, `DO` prefix outside transactions), 148 composite FKs, token/domain tenant check (403 `TENANT_MISMATCH`), provisioning `deploy/db/provision-app-role.sql`, D141–D146, DEPLOY §11. **Local user-secrets now point `ConnectionStrings:Default` to `_dev_app`** (and `ConnectionStrings:Migrations` to the owner); `_dev` is not migrated to RLS.

- **Fixes**: web image creates `.next/cache` owned by the non-root user (`3302a81`, EACCES gone after next deploy). The 30 orphan PNGs of `/opt/medicaldentaire/storage/2026/12/` (no `file_objects` row, no reference in a full data dump of the recette) moved to `/opt/medicaldentaire/backups/orphans-20261204/`; empty `storage/2026/` removed.
- **Test database**: `medicaldentaire_test` (role of the same name, no superuser, no bypassrls) on the VPS; integration tests only accept a database ending in `_test` (user-secrets `MD_IT_DATABASE`), one throwaway schema per run, stale `it_*` schemas dropped.
- **TEST-01** (merged `93da84f`): pure core rules moved into the domain (CUMP, FEFO, stock levels, allocation, cash balance, price breaks, credit limit, credit notes, receipt discrepancies, totals/VAT), 154 unit + 14 property-based tests (CsCheck, 1 000 runs each), core domain line coverage 93.1 %. CORE-01 (cash payment out of an open till could make expected cash negative) fixed; CORE-02 (centime rounding across several credit notes of one line) decided: last credit takes exactly what remains.
- **THEME-01** (merged `c81d6b8`): « Apparence » panel (palette icon in the top bar on tablet/desktop, user menu everywhere), 8 palettes × light/dark (`medical` default = previous tokens unchanged, `blue`, `orange`, `navy`, `turquoise`, `violet`, `slate`, `graphite`), per-user preference (profile + cookie, rendered server-side, no flash), tenant default + lock in Paramètres → Société → Identité visuelle, `pnpm check:contrast` (WCAG AA, 8 × 2 × 31 pairs pass; one documented exception: default amber chart colour 2.75:1). Migration `Palettes`. D136–D140.
- **Local disk D: was full** (8 KB free, builds failing): finished agent worktrees removed (branches kept), ~3 GB free. Free more space on D: before heavy work.

## Lot STORAGE + IDENTITY + SITE + UI fixes + test plan (2026-12-04)

- **STORAGE-01** (D121–D127): `IFileStorage` (local, S3-ready via `Storage:Provider`), table `file_objects` (ex-`stored_files`, ids kept), tree `/opt/medicaldentaire/storage/tenants/{tenantId}/{branding | vitrine | products/{productId}/images | documents/{type}/{yyyy}/{numéro}.pdf | attachments/{entity}/{id} | imports/{yyyy-mm} | exports}`. Magic-byte checks (PNG/JPG/WEBP/PDF/XLSX/ICO, no SVG), size per category, EXIF stripped, SHA-256. Private files: `/api/files/{id}` (tenant + session) or 5-min signed link `/api/files/{id}/link`; public: `/api/public/files/{id}` (immutable cache). Validated documents archived once and served byte for byte (hash checked); storage worker (5 min) archives recent validations, moves pre-existing files into the tree, purges exports > 7 days. Product imports keep the workbook. Daily host backup covers the whole storage folder (checked: `pghote_medicaldentaire-storage_20261204_031501.tar.zst`).
- **BRAND-01** (D128–D129): Paramètres → Société → **Identité visuelle**, 8 slots with fallbacks (`GET/POST/DELETE /api/settings/branding/{primary|vertical|dark|symbol|monochrome|favicon|app-icon-180|app-icon-512}`); used by ERP shell (open / collapsed / phone), sign-in (vertical), public header (dark mode swap) and dark footer, A4 PDFs (vertical + symbol watermark), tickets (monochrome), favicon, apple-touch-icon, `/manifest.webmanifest`.
- **SITE-02** (D130–D131): `/api/public/site` now returns `catalog` (categories « Visible sur le site » + up to 12 featured products, prices only if « Afficher les prix sur le site ») and `services` (`/api/settings/showcase/services`, `…/adopt`, `…/categories`, product `/api/catalog/products/{id}/site|image`). ICE/RC/IF hidden on the site unless « Afficher les mentions légales sur le site ».
- **UI** (D132): eye toggle on every password field (`PasswordInput`), global cursor rules in the base layer, public footer without legal ids.
- **Test plan**: `docs/recette/PLAN_DE_TEST_A_Z.md` + `.pdf` (Parts A / B / C); `docs/demo/*` and older recette scripts point to it.
- **Checks**: backend 180/180 green (1 old test updated: the legacy logo route now follows the 1 MB primary-slot limit), frontend typecheck / lint / build OK, `check:messages` OK. Deployed `9f9c81d` on altima.ma (healthy, migration `FileStorage` applied). Altima logo set loaded into the 8 slots through the API (@2x versions); categories Dentaire / Médical marked « Visible sur le site » and 3 featured products. Checked on altima: `/api/public/site` returns the 8 logos, 2 categories, 3 featured products, 5 template services, no ICE/RC/IF; favicon served as `image/x-icon`; invoice PDF = vertical logo + symbol watermark; 80 mm ticket = monochrome logo; storage on the VPS: every row under `tenants/…` (10 branding, 94 documents archived by the worker).
- **Seen on screen**: public homepage (horizontal logo; inverse logo in dark mode; products, services, footer without legal ids), sign-in (vertical logo, password eye). Not yet seen with the eyes: ERP sidebar open / collapsed / dark (needs a signed-in session) — first thing to check.
- **Open points**: 30 orphan PNGs left under `/opt/medicaldentaire/storage/2026/12/` (no database row, older logo replacements): left in place, delete by hand if wanted. Web container logs `EACCES mkdir /app/.next/cache` (Next.js cannot persist its cache on disk; in-memory cache still works) — give the `nextjs` user a writable `.next/cache` in the web image. Logos changed through the API (not the screen) appear on public pages after the 5-minute cache; the screen refreshes them at once. Invoices validated before the upload keep their archived PDF (by design, D126).

## Domain altima.ma (2026-12-04)

`altima.ma` is the default domain of the application on the VPS (vhost `deploy/nginx/medicaldentaire-altima.conf`, certificate `altima.ma` covering `www.altima.ma`, which redirects 301 to `https://altima.ma`). The former recette sub-domain, its vhost and its certificate are removed; **delete its DNS record in Cloudflare**. Tenant `demo` renamed « Altima Solutions » and owns the domain `altima.ma` (company and public-site name « Altima Solutions », neutral placeholder logo until the real one). New rule: on a tenant's domain only that tenant's accounts sign in, so « Démo Guide » is internal only (SSH tunnel, §5).

Checked headless on 2026-12-04 (`e37f245`): https://altima.ma public homepage « Altima Solutions », `/login`, admin sign-in → `/dashboard` (header logo), invoice PDF; `www` → 301; « Démo Guide » refused on altima.ma (401) and accepted through the tunnel; the former sub-domain no longer answers. The web image now bakes the real API address into its `/api` rewrite (it kept the development default, so the tunnel could not sign in). **Open:** `pnpm demo:check` through the tunnel is not green yet — run 1: 11/13 (09 lost a product pick in « Ou choisir un produit… », 12 cascades), run 2: 6/13 (06 receipt line update answered HTTP 400 on blur, later modules cascade). Different module each run: timing under the extra tunnel + Next proxy hop, to investigate (13/13 earlier the same day through nginx).

## Lot B — URL without language, functional tour, store POS, activity journal (2026-12-04)

Online on the recette (now **https://altima.ma**) on `2ecb437` (healthy; migrations `AuditJournal` + `PosStore` applied on the recette and `_dev`). Backend 172/172; frontend typecheck, lint (0 error), messages, build OK; acceptance scenario `pnpm demo:check` 01 → 13 against the recette (see `docs/recette/ANOMALIES.md` « Tour fonctionnel du 2026-12-04 »).

| Ticket | Commits | What |
|---|---|---|
| URL-01 | `312684a`, `37f95c4`, `44cc8b7` | Language out of the URL (`/dashboard`, `/sales/quotes`…): cookie `NEXT_LOCALE` > Accept-Language > FR, user preference written to the cookie at sign-in and by the switcher (also saved to the profile); `/fr|/ar|/en/...` → 301 + cookie (D98). Web container now runs with `HOSTNAME=localhost` (internal rewrite must match the server origin, else redirect loop); health probes on `/login`. E2E runner IP exempt from the sign-in throttle on the recette only (`E2E_EXEMPT_IPS` in `.env.prod`, ignored in Production, D99) |
| TOUR-01 | `e6cd349`, `15fb547`, `fe6e631` | Functional tour: variant attributes were wiped on every product save and could not be entered → editable attributes + « Générer une grille » (size × colour). Module 13 (variants, complete receipt, levels, movements with user / date / document). TST-01/02 fixed. Anomalies TOUR-01…07 in ANOMALIES.md |
| POS-02 | `6334ae9`, `3006fb1`, merge `8ac4fb0`, `2ecb437` | Full-screen store POS `/cash/pos` (grid by category, scan always on, ticket, F1–F12, variants grid with stock), payment screen (modes, keypad, quick amounts, split, stamp duty, change), TICKET (TK-…) or FACTURE (ICE required), ticket → invoice later, returns / credit notes with pro-rata and lot/serial restock, refund cash/card or customer credit, 80/58 mm ticket + auto print + reprint (`ReceiptPrinter` interface for ESC/POS later), Caisse › Tickets de caisse, Paramètres › Caisse. Permission `Cash.PosReturn` (D100–D109) |
| AUDIT-02 | `9ea370d`, merge `290fca4` | Activity journal: every create/update/delete/status change with user + role at the time, IP, tenant, document, field old → new; DB trigger refuses update/delete. Human sentences FR/AR/EN with links. Paramètres › Journal d'activité (filters, search, Excel, `Audit.View`), « Historique » on 17 documents + product / customer / supplier, functional stock movements journal (filters, Excel). Tenant isolation tests (D110–D119) |
| OPS | `chore(deploy)` | **VPS disk was full (100 %)**: deployments failed and the demo reset could not dump. Old MedicalDentaire images removed (only this project's), deploy now keeps current + previous images only. Disk 90 % — the rest is other projects' Docker images / build cache (not touched: `docker system prune` forbidden) |

Not verified: selling screen of the POS in AR/dark on a real touch screen (closed-register screen checked), real thermal printer, held tickets live in the till's browser only (D107), stamp duty not refunded on a return (D103).

## Lot A — public homepage (SITE-01) ✅ (2026-12-04)

Commits: `c0af9c3` (feature) · `19a3aba` (editor no longer flashes « no access » while the session loads) · `512ac99` (knowledge `site-vitrine.md`, admin and sales guides, decisions D89–D97) · `145fc9b` (`docs/SAAS_AUDIT.md` + lots SAAS-01…14 in `ROADMAP.md`) · `6d6b8d4` (prod web container on the host network: the server-rendered homepage must reach the API on the host loopback, it fell back to the sign-in page otherwise).

**Online on the recette** (today https://altima.ma) on `6d6b8d4`, healthy; migration `PublicSite` applied on the recette by the deploy.

- **URL**: `/` → the tenant's public homepage (`/fr`, `/ar`; English shows French). « Se connecter » top right, « Accéder à mon espace » with a session. ERP dashboard moved to `/dashboard`.
- **Sections** (on/off and order): header, Accueil, Nos produits, Nos services, Pourquoi nous (chiffres clés), Marques partenaires, Qui sommes-nous, Contact (form + details + map), footer (legal mentions, social links).
- **Where to edit**: Paramètres → Société → « Identité visuelle et secteur » (sector, colour, favicon, logo); Paramètres → Site vitrine (texts FR/AR, lists, images, contact details, SEO, Aperçu, Site publié); Ventes → Demandes de contact.
- **Checked**: backend 155/155 (full suite, migration `PublicSite` applied on `_dev`), typecheck, lint 0 error, build; page text `/fr`, `/ar` (RTL, no horizontal scroll), `/fr/login`, Site vitrine (FR and AR, no untranslated label), Demandes de contact; dark mode on the public page. Tenant name and logo: ERP header, sign-in, tab title / favicon, PDFs (`PrintableDocuments` reads company + logo), e-mails (`{societe}` = company name). Not checked: a real contact submission end to end with SMTP on.
- **Customer must supply**: real photos (hero, categories, about, share image 1200 × 630), logo, favicon, exact brand colour, Amine's texts (FR + AR), verified key figures (template ones are indicative), authorised partner brands, social links, shop URL.
- **Open points** (all in `SAAS_AUDIT.md`): « Cabinet / clinique » form label is medical vocabulary (SAAS-02); contact notification e-mail hard-coded in French (SAAS-03); tenant colour only on the public site and sign-in, not the ERP (SAAS-02); Google Maps iframe built from the address — confirm privacy wording with the customer.

## 1. Exact state (2026-12-03 night, end of the full acceptance-test session)

| Item | Value |
|---|---|
| Branch | `develop` (pushed). Lot B merged (POS-02, AUDIT-02 worktree branches merged into develop) |
| Phase | **Phase 1 complete + business modules + full acceptance test (RECETTE-01)**: scenario 01→12 automated, 15 anomalies found, all blocking/major fixed and deployed. Next: TST-01/02 (two test-script fixes), MONEY-01, native AR review, accountant validation, then Phase 2 |
| Migrations | … `CompanyLogoAndCapital`, `PosAmountReceived`, `SupplierCreditNotesAndCreditLimit` (DEC-01, data migration of credit notes + permission grants), `Deliveries` (LIV-01), `ComplianceAccounting` (COMPTA-MA-01: accounting settings, account mappings, period closures, payment stamp duty, backfill of missing due dates = date + 60 d), `MailAndDunning` (MAIL-01: mail settings, templates, outbound e-mail queue + attachments + document links) — all applied on `medicaldentaire_dev`, `AccountingCatalogView` (REC-05: Catalog.View for the Accounting role) — applied on `_dev` and the recette, `PublicSite` (SITE-01: showcase site, contact requests, tenant domains, sector / brand colour / favicon, public files) |
| Backend tests | 172/172 green (2026-12-04, after lot B) |
| Frontend checks | typecheck, ESLint (0 errors, 3 old warnings), messages (1802 keys). E2E journeys against the recette: green except the new REC-15 test (TST-02, regex typo in the test). Acceptance scenario `pnpm demo:check`: 11/12 (12 fails on stale expected data TST-01) |
| Servers | Local API and web stopped. **Recette online** (today https://altima.ma) on `6d6b8d4` (healthy, public homepage at `/`) |
| Database | Still through the SSH tunnel: VPS port 5432 is closed (I1, D54) |
| Demo data | Tenant « Démo Guide » (`@md-guide.test`) reset to the guide's starting state on 2026-12-03 21:04; reset again before each manual run: `ssh nocido /opt/medicaldentaire/app/deploy/reset-demo.sh`. Tenant « Altima Solutions » (formerly « Medical Dentaire Démo », E2E, domain altima.ma) unchanged |

Acceptance-test session (2026-12-03 night): reference scenario `docs/recette/SCENARIO.md`, anomalies `docs/recette/ANOMALIES.md` (REC-01…15, TST-01/02), user guide `docs/demo/00…12` (FR, OK/KO column), automated scenario `frontend/e2e/demo` (`pnpm demo:check`; videos opt-in with `pnpm demo:record`), resettable guide tenant (`dbtool reset-demo`, `deploy/reset-demo.sh`, D86). Fixes: courier stamp duty (D71), reception lots per order line and shortfalls per order line (D87), one supplier invoice for several receipts, Accounting role sees the catalogue, FEFO delivery proposal and per-lot reservation release (D88), dashboard top products net of credit notes, screens refreshed after validations/payments, typed values kept while a record loads.

Business-modules session (2026-12-03): `b555bbe` recette fixes (uploads backed up daily, `docker-compose.dev.yml`) · `b2d8e43` DEC-01 · `37bb93b` sign-in throttle + recette admin · `2f5d5cd` LIV-01 · `72f0961` COMPTA-MA-01 · `7c58459` MAIL-01 · `4d7d943` FR-01. Not checked yet in a browser: the new screens in AR (RTL) and dark mode.

Previous session commits: POS serials · tier prices + payer name · PDF sales · PDF purchasing/POS/labels/logo · knowledge base FR · dashboard · FIX-01 ×2 · statements + scan focus/mute · E2E · POS perf · backend hardening · UI quality · stock 500 fix.

Demo accounts: see `backend/src/MedicalDentaire.Infrastructure/Persistence/Seeding/DemoSeeder.cs` (admin, magasin, stock, ventes, achats, caisse, compta, livreur @demo.ma; dev password in the same file).

## 2. What works and how to test it

### Phase 0 — Foundations ✅
Login (`/fr/login`), silent token refresh, theme light/dark/system, FR/AR/EN with RTL, permission-filtered menu, global search Ctrl/⌘+K, audit log.
Menu after an API restart: the sidebar shows a skeleton while the API boots, then comes back by itself (session retried ~1 min, refetched on focus); if the API stays down, a "Serveur injoignable · Réessayer" block replaces the menu.

### Phase 1 — done (API + screens)
| Module | Test it |
|---|---|
| **Reference data** | Paramètres → Société, TVA & conditions, Utilisateurs & rôles |
| **Products** | Catalogue → Produits (scan + Enter opens the product), Excel export/import, Étiquettes |
| **Partners** | Tiers → Clients / Fournisseurs (price list, balance) |
| **Stock** | Niveaux, Mouvements, Ajustements, Transferts, Inventaires, Alertes, Rappel de lot |
| **Purchasing & receipt** | Achats → Commandes → `BC-2026-00005` → Réceptionner → scan GS1 → Valider |
| **Quotes** (NIGHT-01) | Ventes → Devis → Nouveau devis → client "Clinique Ibn Rochd" → scan `6110000010009` (price from the customer list, 259,60 instead of 295) → Enregistrer → Marquer envoyé / Accepter / Refuser → Transformer en commande (choose warehouse) |
| **Sales orders** | Confirmer (reserves stock FEFO) → Préparer la livraison; Annuler (releases reservations); "Facturer" on a (partly) delivered order invoices all its validated deliveries; channel filter (Direct / Comptoir) |
| **Delivery notes** | Lines proposed FEFO with location + lot; scan each item (progress bar, unknown product → red + message); partial picking → offer to deliver only what was picked; Valider → stock out; Facturer |
| **Invoices** | Draft from delivery → Émettre (legal number FA-…) → Encaisser (opens the payment prefilled) → Faire un avoir; filter "En retard uniquement"; manual invoice; delete a draft |
| **Credit notes** | From an issued invoice: quantities per line, reason, "remettre en stock" → Émettre → invoice balance drops (and stock comes back) |
| **Payments** | Trésorerie → Paiements: Encaissement / Règlement fournisseur, allocation to open invoices (oldest first, editable), remainder = advance; cheque/transfer need a number; row click → detail, allocations, cancel with reason |
| **Cash sessions** | Trésorerie → Sessions: register cards (open with float / view session), new register; session: expected cash, totals by method, Mouvement (dépense/apport/retrait), Clôturer with counted amount → difference |
| **POS** | Trésorerie → Caisse comptoir: closed → "Ouvrir la caisse"; scan `6110000010122` and `6110000010092`, type 200 in "Montant reçu" → change 66,80 → F9 or Encaisser → receipt (invoice link, change, 80 mm ticket print); split payment; optional customer (reprices the cart) |
| **DEC-01 — supplier credit notes, price variance, credit limit, refunds** | Achats → Factures fournisseur → validate an invoice at a price ≠ receipt cost → « Écart de prix » link (Achats → Écarts de prix d'achat: CUMP before → after, revaluation, variance) · « Avoir (remise) » on the invoice, or Achats → Retours fournisseur → « Créer l'avoir » → Valider (auto-allocated to the invoice, « Affecter » for the rest, PDF, supplier statement) · Ventes → Commandes → Confirmer for a customer over its plafond → dialog (admin: « Forcer avec dérogation » + motif) · Ventes → Avoirs → « Émettre l'avoir » (compta/admin) → « Affecter » / « Rembourser » · Tiers → Clients → encours / plafond card + « Rembourser » · Stock → Ajustements validated by `stock@demo.ma` only |
| **LIV-01 — deliveries** | Ventes → Bons de livraison → a validated BL → « Expédier » (or Livraisons → Expéditions → « Nouvelle expédition ») → address/contact prefilled, montant à encaisser proposé → « Créer l'expédition » → « Marquer prête » → « Bordereau » · Livraisons → Tournées (order, « Feuille de route ») · sign in as `livreur@demo.ma` → Ma tournée → « Démarrer » → « Livrée » (name + signature, cash) · Livraisons → Remises des fonds → « Créer la remise » → « Valider la remise » → invoice paid (Trésorerie → Paiements) · « Signaler un échec » → « Retour en stock » (stock back, order reopened, draft avoir if invoiced) · Livraisons → Transporteurs (Atlas Express, Rapide Colis; « Paramètres de livraison ») · dashboard « Livraisons » tiles |
| **COMPTA-MA-01 — Moroccan compliance** | Paramètres → Comptabilité & conformité (« Conformité »: stamp duty, default 60 days, aging buckets, fine, VAT regime · « Comptes comptables »: CGNC mapping, « Valeurs par défaut » · « Clôture de période »: « Clôturer » / « Rouvrir » admin + reason, audited) · Paiements → « Encaissement » in Espèces shows the stamp duty; POS shows « Droit de timbre » + « Total à payer », ticket prints it · Comptabilité → Journaux comptables (VTE/ACH/CAI/BQ/OD, « Exporter CSV » / « Exporter Excel », every piece balanced) · TVA (collected / deductible, débits or encaissements, « Relevé des déductions » DGI layout) · Balance âgée (customers/suppliers, Excel synthèse + détail) · Retards de paiement (quarter, indicative fine) · Droit de timbre (month, Excel). A document dated in a closed period → `PERIOD_CLOSED` (FR/AR/EN). All values « à valider par le comptable » (D71–D77). |

| **MAIL-01 — e-mails and customer dunning** | Paramètres → E-mail (« Serveur SMTP »: disabled by default, password write-only/encrypted, « Envoyer un e-mail de test » · « Modèles » FR/AR per document and reminder level, « Rétablir le modèle par défaut » · « Niveaux de relance » 0/15/30) · « Envoyer par e-mail » on quotes, issued invoices, issued credit notes, customer statements (Tiers → client → Relevé) and purchase orders: language FR/AR, recipients from the partner + contacts, PDF attached, block « E-mails envoyés » (En attente → Envoyé / Échec, 5 attempts) · Ventes → Relances: overdue invoices, days overdue, last reminder, suggested level, « Envoyer les relances » (one e-mail per customer, optional statement PDF) · Tiers → client → onglet « Relances ». Nothing is sent automatically (D82). Without SMTP settings every send is refused with `MAIL_DISABLED` |
| **FR-01 — French wording pass** | 107 fr.json strings + PDF/e-mail/export labels harmonised (one term per concept: « Imputer » instead of « Affecter », « MAD » everywhere, « Vente comptoir », « Nouvel encaissement » / « Nouveau décaissement », permission labels as verbs); glossary « Termes retenus » table in `docs/knowledge/fr/01-glossaire.md`; knowledge labels re-aligned; deliveries added to the dashboard, settings and commercial/comptable/administrateur guides (D84–D85) |

Every new screen: FR/AR (RTL)/EN, light/dark, permission gate on the page, loading skeleton, error state with Réessayer, empty state. Checked in the browser: FR dark for the whole chain, AR light for the POS.

Full test scenario (≈10 min): quote for Clinique Ibn Rochd → convert → confirm → deliver by scan → invoice → issue → Encaisser by cheque → balance 0; open `CAISSE-1`, sell 2 items in cash, close the drawer.

## 3. Known bugs, gaps and incidents

| # | Item | Cause | Fix / plan |
|---|---|---|---|
| W1 | POS serials | — | **Done** (`ae771a1`): serial asked on scan (GS1 AI 21 used directly), checked server-side (variant, availability, duplicates), tests |
| B1 | Print buttons | — | **Done** (NIGHT-02, `afb169b`, `e2f0823`): every document prints FR/AR/bilingual. Gaps: supplier invoices/returns have no print |
| B3 | Empty menu after API restart | Fixed (`dcc7fb0`) | Retest: restart the API with the app open |
| B4 | Dashboard | — | **Done** (`5879c02`). Margin dated by stock exit vs revenue by invoice; "today" is UTC; top products ignore credit notes |
| B5 | POS sale took 3–6 s | 88 SQL round-trips | **Done**: 18 round-trips, 1,4 s through the tunnel (< 1 s expected on the VPS) |
| B6 | Quantity breaks on quantity change | — | **Done** (`fa93aca`): re-priced after 400 ms unless the price was typed by hand (quotes, orders, invoices, POS) |
| B7 | Payer name for cashiers without partner access | — | **Done** (`fa93aca`): open documents return the partner name. Gap: without Partners.View the POS sells only to walk-in customers (a light customer lookup under Cash.Pos would fix it) |
| B8 | Receipt line with écart "Endommagé"/"Non conforme" probably fails ("Vérifiez les champs en rouge") | Motif required but its field appears only once an écart is set | **Fixed** (FIX-01) |
| B9 | "Réceptionner" clicked twice creates two draft receipts for the same reliquat | No check for an existing draft | **Fixed** (FIX-01) |
| B10 | Supplier return of serial-tracked items likely fails ("Un numéro de série par unité est requis") | Return dialog sends no serials | **Fixed (serial picker needs Stock.View)** (FIX-01) |
| B11 | CUMP slightly off when one receipt holds two lines (two lots) of the same product | Second line's average ignores the first line's quantity | **Fixed** (FIX-01) |
| B12 | Role names not translated ("Administrator", "Warehouse"…); "Ajouter" used for both new user and new role | — | Quality pass |
| B13 | Backend validation messages (SKU, Excel import report) are English text, not translated | Messages built server-side | Quality pass: return codes, translate in the UI |
| Q3 | Decision: customer credit limit is stored but not enforced | — | **Done** (DEC-01, D58/D59): enforced at order confirmation, delivery validation and invoice issue; override « Dérogation plafond » with audited reason |
| B14 | Transfer refused within one warehouse (can't move to a quarantine location of the same warehouse) | Origin = destination check on warehouses, not locations | **Fixed** (FIX-01) |
| B15 | Full count freezes expected quantities at opening: a delivery during the count is counted as a loss again | Snapshot not adjusted for movements | **Fixed at validation; residual: a location counted before a movement on it would show a false gain → proper fix = per-line count timestamp** (FIX-01) |
| B16 | Stock CSV export button label hard-coded | — | Quality pass |
| B17 | Partly delivered order cannot be cancelled or closed: reservations on the rest stay stuck; a draft delivery note survives its order's cancellation | No "Solder"/close action | **Fixed: "Solder la commande" (status Clôturée)** (FIX-01) |
| B18 | Invoice due date computed when the draft is created, but the invoice date is reset at issue → due date too early on old drafts | — | **Fixed** (FIX-01) |
| B19 | Quote status "Expiré" never set | — | **Fixed (Expiré computed; accept/convert refused until the validity date is extended)** (FIX-01) |
| Q4 | Decision: credit-note excess "Excédent à rembourser" has no refund screen (outgoing customer payment) | — | **Done** (DEC-01, D61/D62): excess stays as customer credit (« Affecter » to later invoices) or « Rembourser » (cash/cheque/transfer, outgoing payment) |
| B20 | POS card/cheque/transfer payments seem not attached to the cash session (only cash) → "Ventes et encaissements par mode" shows only Espèces | — | **Fixed (all POS payments attached to the session)** (FIX-01) |
| B21 | An existing advance cannot be applied to a later invoice (workaround: cancel and re-record the payment) | No re-allocation action | **Fixed ("Affecter" on a payment)** (FIX-01) |
| B22 | No logo field on Paramètres → Société (needed by PDFs) | — | NIGHT-02 part B |
| B23 | "Annuler le paiement" requires the Encaisser permission even for supplier payments; closed-session error says "ouvrez la caisse" | — | **Fixed** (FIX-01) |
| B24 | Statements: supplier returns carry no amount (absent from supplier statement); credit-note excess not shown; payment cancellation dated by last update | Model gaps | **Done** (DEC-01, D57/D61): supplier credit notes and customer refunds/credit in the statements. Residual: supplier returns without credit note still carry no amount; payment cancellation still dated by last update |
| Q1 | Decision: supplier invoice price ≠ receipt price changes only the debt, not the CUMP; no supplier credit note | — | **Done** (DEC-01, D56/D57): CUMP pro rata of what is still in stock + traced price variance; supplier credit notes Retour / Remise |
| Q2 | Decision: demo role "Warehouse" cannot validate receipts/inventories; "Sales" cannot issue credit notes | Demo role templates | **Done** (DEC-01, D60): Warehouse validates receipts; new role Responsable stock; Sales drafts credit notes, Accounting/admin issue |
| G3 | Supplier refund of excess supplier credit (supplier pays us back) | Not in DEC-01 scope | Credit stays available for later invoices; add an incoming supplier payment allocated to the supplier credit note if needed |
| G4 | Price variances have no accounting entry | No accounting export yet | Phase 2 accounting export (variance and revaluation amounts are stored per line) |
| I1 | SSH tunnel still required | Port 5432 of the VPS is closed from outside (checked 2026-12-02); EduPro also uses `localhost` in dev. A direct connection would need a VPS change (`listen_addresses`, `pg_hba.conf`, firewall), which is out of bounds | Keep the tunnel with keep-alive (`-o ServerAliveInterval=30`). Your decision: open 5432 to your IP only (+ SSL) if you want a direct connection |
| I3 | `dotnet build` fails with "file locked" while the API runs | Running API holds the DLLs | Stop the API before backend builds |
| G1 | QuestPDF Community licence | — | Validate with the client |
| T1 | **Full suite red on `develop` (`d3b211c`): 99 failed / 269 passed / 1 skipped** — all failures at 0 ms, fixture `ApiFactory.InitializeAsync` throws « The logger is already frozen » | Serilog bootstrap logger (`Program.cs:8`, `CreateBootstrapLogger`) is frozen by the first host; a second API host built in the same test process (added by the TEST-01/02 tests) fails. Test harness issue, not product; each test class passed when run alone | **Fixed** (`18f299c`): setting `Serilog:PreserveStaticLogger` set by `ApiFactory` only; full suite green, deployed |
| T2 | **RLS not merged**: one full run on `feature/rls-isolation` after merging develop = 110 failed / 266 passed / 1 skipped | Mostly T1 (same 0 ms fixture failure) + the 3 `ImmutabilityTests` (real failures, 7–12 s, cause not captured: the run output was filtered) | **Fixed** (`37d0252`, merged `957149e`): raw SQL of the tests now runs as the owner role; deployed |
| T3 | CORE-03 (majeure, open): a tenant can write another tenant's ids (cash register on a foreign warehouse → 200; foreign article on an invoice line → 500). No data read across tenants | Commands store received ids without a tenant check; FKs accept them on `develop` (composite FKs on the RLS branch refuse them) | **Fixed** (`37d0252`): database refuses (composite FKs + `WITH CHECK`), API 404; test re-enabled; deployed `957149e` |
| G2 | Playwright | — | **Done**: 4 journeys (reception, sale→invoice, POS, dashboard/statement) — `pnpm test:e2e` 7 passed, 3 skipped (fr-only in ar) |

### À couvrir par MONEY-01
Money rules to cover with dedicated tests (one numeric case each, rounding included):
- CUMP pro rata on a supplier invoice price ≠ receipt cost: units still in stock = min(qty, accepted − returned, lot/variant on hand); new CUMP = (Q×C + s×d)/Q (≥ 0, 4 decimals); revaluation = (C' − C) × Q (2 decimals) — D56.
- Purchase price variance = round2(qty × d) − revaluation; invoice line without receipt → all variance; return credited at another price → variance without CUMP change — D56/D57.
- Supplier credit note allocation: auto to the origin invoice = min(available, balance); manual « Imputer » ≤ available and ≤ each balance; supplier invoice balance = TTC − paid − credited; supplier balance and statement signs — D57.
- Customer outstanding: issued invoices balance + uninvoiced confirmed order lines (closed orders: delivered − invoiced) − unallocated advances − available credit notes, floored at 0 — D58.
- Credit limit check: confirm (order TTC), delivery (0, skipped if overridden order), invoice (uncovered part); limit 0 = none; override needs permission + reason — D59.
- Customer credit balance and refund: available = TTC − allocated − refunded; refund ≤ available, oldest credit notes first; cash refund → cash session −amount; cancelling the refund restores the credit; statement signs (credit note −TTC, refund +amount) — D61/D62.

- LIV-01 COD default: Σ open balance of issued invoices behind the shipment's BLs + Σ (delivered − invoiced) × order line TTC ÷ ordered qty + billable fee TTC (fee HT × (1 + VAT)) when not on an issued invoice, round2 — `Application/Deliveries/Shipments.cs` `CodCalculator` (D69).
- LIV-01 carrier COD commission = collected ≤ 0 ? 0 : round2(max(min, fixed + collected × % / 100)) — `Domain/Deliveries/Deliveries.cs` `Carrier.CodCommission`; remittance line carrier fee default = shipment delivery fee + commission, remitted default = max(0, expected − fee) — `Application/Deliveries/Remittances.cs` (D69).
- LIV-01 remittance reconciliation: difference = round2(remitted + carrier fee − expected), reason required ≠ 0; totals = Σ lines; payment per shipment = remitted + carrier fee, allocated oldest open invoice first ≤ balance, rest = advance; shortfall stays on the invoice — `CodRemittance.Recalculate` / `RemittanceHandlers` (D69).
- LIV-01 delivery fee billing: invoice line qty 1 × fee HT at the fee item's VAT (standard line rounding), on the invoice drafted from the BLs or a separate draft — `DeliveryFees` in `Shipments.cs` (D64).
- COMPTA-MA-01 stamp duty = round(amount × rate / 100) per rounding (Cent / DirhamUp / DirhamNearest), ≥ minimum — `Domain/Accounting/Accounting.cs` `StampDutyRule.Compute`; POS cash short of amount + duty → allocated = `StampDutyRule.CoverableAmount` (largest x with x + duty(x) ≤ cash), change = given − paid − duty on top — `Payments/Cash.cs`. Ex.: 1 230,00 → 3,08; given 1 300 → change 66,92; given 1 230 → allocated 1 226,93.
- COMPTA-MA-01 aged balance: balance at as-of = TTC − payments ≤ as-of − credits ≤ as-of; days = as-of − due; bucket 0 = not due, then (b[i-1], b[i]], > last — `ComplianceReports.AgingBucket`.
- COMPTA-MA-01 late payments: days late per payment (or to quarter end if unpaid); fine = round2(amount × (first + next × (ceil(days/30) − 1)) / 100) — `LatePaymentFine.Compute`, `ComplianceReports.LateAsync`. Ex.: 20 000 × 46 d → 770,00.
- COMPTA-MA-01 VAT on encaissements: per-rate pro rata of each allocation (HT and VAT), highest rate absorbs the rounding so Σ = payment — `AccountingData.Prorate`; journal totals per rate, refunds negative, credit notes on the débits basis — `Vat.cs`. Ex.: 6 535 of 13 070 → 1 000,00 + 35,00.
- COMPTA-MA-01 entries: one balanced piece per invoice/credit note/supplier invoice & credit note/price variance/payment (stamp duty on 4458 or 6167)/cash movement/carrier remittance; `EnsureBalanced` per piece — `Entries.cs`.
- COMPTA-MA-01 period lock: guarded types, drafts free, settlement-only changes allowed, any other change dated ≤ lock date → PERIOD_CLOSED; reopen sets lock = from − 1 — `PeriodLock.cs`.

- MAIL-01 reminder total: « Total dû » / `{total}` = Σ balance (TTC − paid − credited) of the customer's selected overdue invoices; level escalation dates (due + days[n], last reminder + days[n] − days[n−1]) — `Application/Mail/Dunning.cs` `RenderAsync`, `Domain/Mail/Mail.cs` `DunningRule.Suggest`. Ex.: 12 450,00 + 3 520,00 = 15 970,00; due 31/10, L1 sent 03/12 → L2 on 18/12.

MAIL-01 known gaps: partners have no preferred language (FR by default in the dialogs, AR chosen by hand); no automatic/scheduled reminders (D82); the queue assumes one API instance (no row lock); failed e-mails are not re-sent automatically (send again); replies and bounces are not read; a statement sent from the dunning dialog is year-to-date; supplier statements cannot be e-mailed yet; new screens not checked in a browser (AR/dark) and AR templates to proofread; the recette VPS must allow outbound SMTP (587/465).

COMPTA-MA-01 known gaps: no payment receipt PDF (duty shown on payment detail, POS receipt and ticket); no stamp duty on driver/carrier COD; cancelled payments and cash-session differences produce no entry; aged balance ignores unallocated advances and credit notes; exports are FR only; DGI e-invoice transmission (UBL) only analysed (D76); new screens not checked in a browser (AR/dark) and AR texts to proofread; no dedicated MONEY-01 tests yet.

LIV-01 known gaps: shipments list has a fixed sort (date, route order, number); carrier fees have no accounting entry (Phase 2 export); a returned shipment does not credit its delivery fee; real carrier APIs, outbox publisher and WooCommerce sync are Phase 2; AR texts of the new screens need proofreading; new screens not yet checked in a browser (AR/dark).

### Termes AR à faire relire par un natif
FR term → current AR → why (UI = `frontend/messages/ar.json`, PDF = `Infrastructure/Pdf/DocumentRenderer.cs`, e-mail = `Application/Mail/MailTemplates.cs`). Not rewritten in FR-01.
- **Documents** — Bon de livraison → UI « وصل تسليم » / PDF « سند التسليم » → two terms for one document.
- Bon de réception → UI « وصل استلام » / PDF « سند الاستلام » → same inconsistency.
- Commande fournisseur / bon de commande → UI « طلبيات الشراء », PDF « طلبية شراء », e-mail « طلب شراء » → three forms.
- Avoir → « إشعار دائن » ; « Avoirs imputés » → « الإشعارات المخصومة » → « مخصومة » (deducted) is doubtful for « imputé ».
- HT / TTC → UI « دون ضريبة / مع الضريبة », PDF « دون احتساب الرسوم / مع احتساب الرسوم » → pick one.
- **Paiements** — Imputer / imputation → « تخصيص / التخصيصات » → generic « allocation »; check the usual Moroccan accounting verb.
- Encours → dashboard « المستحق », plafond block « المستحقات الجارية » → inconsistent.
- Échu → « المتأخر » (late) → a due-date term (« الحال أجله ») may be expected.
- Reste dû → « المتبقي » → probably « المبلغ المتبقي المستحق ».
- Contre-remboursement → payment mode « الدفع عند التسليم », carrier commission « عند الاستلام » → inconsistent.
- **Stock** — Lot → PDF « الحصة » (share), Rappel de lot → « استرجاع الحصة » → « الدفعة / رقم الدفعة » usually used for batches.
- CUMP → « التكلفة المتوسطة » → « المرجحة » (weighted) missing.
- Inventaire tournant → « جرد دوري » (periodic) → not the same notion as a rotating count.
- **Ventes** — Solder la commande → « تصفية الطلبية » → « تصفية » also means liquidation.
- « Clôturer la commande ? Le reliquat ne sera plus attendu. » → AR only « إغلاق الطلبية؟ » → reliquat sentence missing.
- Relance / relances clients → « التذكيرات / تذكيرات الزبناء » → check whether « تذكير بالأداء » is expected on dunning e-mails.
- **Livraisons** — Livreur → UI « سائق داخلي », PDF « السائق » (driver) → « عامل التوصيل » / « الموزع » may fit better.
- Expédition → UI « شحنة », PDF « الإرسالية » → inconsistent.
- Remise des fonds → « تسليم الأموال » → check the usual term for a cash-on-delivery settlement.
- **Comptabilité** — Régime des débits / des encaissements → « نظام الفوترة / نظام التحصيل » → check the wording of the Moroccan tax code (CGI).
- TVA déductible → « الضريبة القابلة للاسترجاع » (recoverable) while TVA collectée → « الضريبة المحصلة » → check the pair used by the DGI.
- Relevé des déductions → « كشف الخصومات » → check the DGI form name.
- N° pièce → « رقم القيد » (entry) → pièce and écriture are separate notions in the CGNC.
- Patente → « الضريبة المهنية » → now « الرسم المهني » (taxe professionnelle)?
- Droit de timbre → « واجب التنبر » → confirm singular vs « واجبات التنبر ».

## 4. Remaining work

Legend: **DAY** = 1–2 h, small tickets done while you are here, with a quick test from you between each. **NIGHT** = 3–6 h autonomous block.

### NIGHT-01 — Sales, payments and POS screens — DONE
- Tickets: quotes list + editor (send / accept / convert to order), sales orders (price from customer list, confirm = reservation, cancel), delivery notes (picking by scan, lot per line, validate), invoices (from deliveries, issue, credit note), credit notes, payments in/out (allocation to open invoices), cash sessions (open / movements / close with counted amount), POS counter screen (scan, cart, cash/card, change, receipt).
- Depends on: nothing (API done and tested).
- Done when: every sales/cash menu entry works in FR/AR, dark mode checked, typecheck/lint/messages green, one commit per screen group, pushed.
- You test: create a quote for "Clinique Ibn Rochd" → convert → confirm → deliver by scan → invoice → issue → record a cheque → balance drops; open `CAISSE-1`, sell 2 items with cash, close the drawer.

### NIGHT-02 — PDF documents — DONE (`afb169b`, `e2f0823`) · KNOWLEDGE-01 — DONE (`72053fa`) · Dashboard — DONE (`5879c02`) · DAY-01 location labels — DONE (in `e2f0823`)

FIX-01 — DONE (`bea7e2a`, `cae5ada`) · DAY-02 statements + DAY-03 robustness — DONE

NIGHT-03 E2E + DAY-06 + B5 — DONE

Quality pass — DONE (`cb777f7`, `ff3f940`, stock 500 regression fixed)

### Next: your decisions Q1–Q4 + I1, your test of the priority screens, then Phase 2 (pick the first lot) or ASSISTANT-01 (needs `docs/knowledge` in AR/EN)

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

### Accès recette (HOSTING-01, 2026-12-03)

| Item | Value |
|---|---|
| URL | https://altima.ma (`/` web, `/api` API, `/health` API + PostgreSQL) — tenant « Altima Solutions »; `www.altima.ma` → 301 |
| Internal access | « Démo Guide » is **not** reachable from altima.ma (accounts of another tenant are refused on a tenant's domain). Kept only for automated tests and the guided demo: SSH tunnel `ssh -N -L 14133:127.0.0.1:4133 nocido`, then http://localhost:14133 (see `docs/DEPLOY.md` « Internal access ») |
| Test accounts | `admin@gmail.com` (Administrateur, simple test password — recette only, env `APP_ENVIRONMENT=Recette`), `achats@demo.ma` (Acheteur), `magasin@demo.ma` (Magasinier), `ventes@demo.ma` (Commercial), `caisse@demo.ma` (Caissier), `compta@demo.ma` (Comptable), `stock@demo.ma` (Responsable stock), `livreur@demo.ma` (Livreur) — tenant « Altima Solutions » (slug `demo`), fictitious data |
| Passwords | on the VPS only: `/opt/medicaldentaire/recette-accounts.txt` (mode 600) — `ssh nocido 'cat /opt/medicaldentaire/recette-accounts.txt'` |
| Database | `medicaldentaire_recette` (role of the same name, no superuser) on the host PostgreSQL, separate from `_dev`; daily dump by the host backup script + dump before each deployment |
| Containers | `medicaldentaire-api-1` (127.0.0.1:4131, host network), `medicaldentaire-web-1` (127.0.0.1:4133) |
| Settings | `/opt/medicaldentaire/.env.prod` (secrets, never in git; template `.env.prod.example`) |
| Checked | 6 role logins, cookies `Secure; HttpOnly; SameSite=Strict`, E2E against recette 7 passed / 3 skipped (scan reception → quote → delivery → invoice → cash collection, counter sale with register open/close, dashboard, FR + AR shell and theme), invoice PDF FR/AR |

Deploy an update (from your PC):

```powershell
ssh nocido /opt/medicaldentaire/app/deploy/deploy.sh
```
(pulls `develop`, builds, dumps the DB, migrates, restarts, health-checks; automatic rollback of the images on failure)

```powershell
ssh nocido /opt/medicaldentaire/app/deploy/deploy.sh rollback
```
(previous images; database untouched — see `docs/DEPLOY.md` §4)

E2E against the recette: put the passwords in `E2E_PASSWORD_ADMIN`, `E2E_PASSWORD_CAISSE`… and `$env:E2E_ADMIN_EMAIL='admin@gmail.com'`, then `$env:E2E_BASE_URL='https://altima.ma'; pnpm --dir frontend test:e2e` (Altima Solutions accounts); demo scenario « Démo Guide »: tunnel above, then `pnpm --dir frontend demo:check`. Full guide: `docs/DEPLOY.md`.

### Local development

Commands (PowerShell, from the repository root):

```powershell
ssh -o ServerAliveInterval=30 -o ExitOnForwardFailure=yes -N -L 15432:localhost:5432 nocido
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
