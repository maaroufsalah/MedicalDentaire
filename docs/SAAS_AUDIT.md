# SaaS multi-sector audit

Date: 2026-12-04. Scope: the code base on `develop` measured against the five permanent rules of `docs/ARCHITECTURE.md` §0. Inventory only: nothing is fixed here; each gap is scheduled as a `SAAS-xx` lot in `docs/ROADMAP.md`.

Already done in lot A and therefore **not** listed as gaps: tenant sector setting (`CompanyProfile.Sector`) with a medical-dental and a generic public-site template, brand colour and favicon settings, tenant name / logo in the ERP header, sign-in page and PDFs (company block + logo), `{societe}` placeholder in e-mails, public homepage content per tenant.

Severity: **high** = blocks selling to another sector or country; **medium** = visible oddity or manual workaround needed; **low** = cosmetic, comments, demo data.

## Summary

| Section | Rule | Items | High | Medium | Low |
|---|---|---|---|---|---|
| A. Hard-coded customer / sector / country specifics | 1, 2, 4 | 19 | 6 | 9 | 4 |
| B. Product / stock / scan engine coverage | 3 | 11 | present 1 · partial 5 · missing 5 | | |
| C. Features switchable per tenant | 4 | 9 | no generic mechanism | | |
| D. Tenant isolation and audit trail | 5 | 7 | sound, minor follow-ups | | |

## A. Hard-coded customer- or sector-specific things (rules 1, 2, 4)

| # | Location | What is hard-coded | Rule | Severity |
|---|---|---|---|---|
| A1 | `backend/src/MedicalDentaire.Domain/Catalog/Products.cs:5,26-29`; `frontend/src/app/[locale]/(app)/catalog/products/[id]/page.tsx:35-38,131-136`; `frontend/messages/fr.json:835-840`; import error `IMPORT_DEVICE_CLASS_UNKNOWN` (`fr.json:486`) | Product page always shows a « Dispositif médical » card with medical-device class (`DeviceClass` enum I / IIa / IIb / III) and « N° d'enregistrement »; fields are first-class columns of every product, whatever the sector | 1, 2 | high |
| A2 | `backend/src/MedicalDentaire.Domain/Partners/Partners.cs:6`; `frontend/src/components/partners/partner-list.tsx:21`; `partner-editor.tsx:54` (default `DentalOffice`); `fr.json:912-917` | Customer types are a C# enum (DentalOffice, Doctor, Clinic, Laboratory, Reseller, Individual), also driving the price list per type (`CustomerTypePriceList`) | 1, 2 | high |
| A3 | `backend/src/MedicalDentaire.Application/Showcase/Showcase.cs:389-394` | Contact-request notification e-mail written in French in code (« Nouvelle demande de contact… », « Cabinet / clinique : », « À traiter dans Ventes → Demandes de contact »), language forced to `MailLanguage.Fr`, not part of the editable template catalog | 1 | high |
| A4 | `fr.json:2298` (and the same key in `ar.json`, `en.json`) | Public contact form field labelled « Cabinet / clinique » | 1, 2 | medium |
| A5 | `fr.json:4`, `en.json:4`, `ar.json:4` | `app.tagline` « ERP distribution médicale » (not rendered today, but shipped) | 1 | low |
| A6 | `backend/src/MedicalDentaire.Application/Stock/StockQueries.cs:34` (`ExpiryDays = 90`); `Dashboard/Dashboard.cs:228` (30/60/90); `frontend/src/app/[locale]/(app)/stock/alerts/page.tsx:17-23` (J-90 / J-30 / J-0, `days: 90`); `fr.json:206-212,1098` | Expiry alert horizons fixed for every tenant (medical traceability rule); food or cosmetics need other horizons, clothing none | 2 | medium |
| A7 | `Products.cs:31-32` (`TrackLots = true`, `TrackExpiry = true`); `products/[id]/page.tsx:68` | New products default to lot + expiry tracking; should come from the sector template | 2 | medium |
| A8 | `frontend/src/app/[locale]/(app)/layout.tsx` (no branding); colour only used in `(auth)/login` and `(site)` | Tenant brand colour applied to the public site and sign-in page, not to the ERP shell | 1 | medium |
| A9 | `backend/src/MedicalDentaire.Application/Mail/MailTemplates.cs:30-151`; `Domain/Mail/Mail.cs:9` (`MailLanguage { Fr, Ar }`) | Built-in default texts of document and dunning e-mails live in code, FR / AR only, no EN; tenants can override (`MailTemplate`), but defaults are neither seed data nor per sector | 1 | medium |
| A10 | `backend/src/MedicalDentaire.Infrastructure/Pdf/DocumentRenderer.cs:635-830`; `Application/Documents/PrintableDocuments.cs:18` (`DocumentLanguage { Fr, Ar, ArFr }`) | All PDF captions in an FR / AR dictionary in code, no EN; « Arrêtée la présente facture à la somme de » (lines 778-787) is a Moroccan legal formula printed for every tenant | 1, 4 | medium |
| A11 | `frontend/src/i18n/request.ts:16` (`currency: 'MAD'`); `fr.json` 8 strings with a literal « MAD » (155, 590, 1596-1597, 1692, 1762, 1876, 1886); `PrintableDocuments.cs:506`; `Domain/Settings/Settings.cs:27`; `Application/Documents/AmountInWords.cs` (dirhams / centimes) | Currency: the UI formats every amount in MAD regardless of `CompanyProfile.Currency`; amount in words only knows dirhams | 1, 4 | high |
| A12 | `PrintableDocuments.cs:275-279` | POS ticket time converted with a fixed `Africa/Casablanca` time zone; no tenant time-zone setting | 1, 4 | medium |
| A13 | `Domain/Settings/Settings.cs:10-14` (ICE, IF, RC, Patente, CNSS); `Domain/Partners/Partners.cs:15-17`; `Application/Common/Validation.cs:56` (ICE = 15 digits); `DocumentRenderer.cs:642-648` | Moroccan legal identifiers are fixed columns, labels and PDF lines; ICE format validation always applied | 4 | high |
| A14 | `backend/src/MedicalDentaire.Infrastructure/Persistence/Seeding/DemoSeeder.cs:91-111` (`SeedReferenceDataAsync`, run for any tenant) | Moroccan VAT rates 20 / 14 / 10 / 7 / 0 and French-named payment terms seeded for every tenant | 2, 4 | medium |
| A15 | `Application/Accounting/AccountingSettings.cs:13` (CGNC defaults), `Accounting/Entries.cs:32`, `Accounting/ComplianceReports.cs` (law 69-21 aging and late fines), DGI fields on invoices (DATA_MODEL §6b) | Moroccan accounting compliance always present; only stamp duty has an on / off switch | 4 | medium |
| A16 | `Showcase/ShowcaseContent.cs:74-83,158-160`; `Showcase/Templates/` (`generic.json`, `medical-dental.json`) | Sector templates cover only the public-site content; 7 of the 9 sectors fall back to generic; no template pre-configures categories, variant attributes, units, default tracking or vocabulary | 2 | high |
| A17 | `Seeding/DemoSeeder.cs:72-85`, `DemoSeeder.Modules.cs:28-42`, `DemoSeeder.Later.cs:30-54`, `DemoSeeder.Operations.cs:31` | Demo seed is medical-dental only (company, categories, customers, suppliers, Casablanca warehouse); data is fictitious, but there is no demo per sector | 2 | low |
| A18 | `frontend/src/lib/scan/gs1.ts:2`, `stock/alerts/page.tsx:17`, `components/site/brand-mark.tsx:4` | Code comments justify behaviour by "medical packaging" / "medical traceability" or use « Medical Dentaire » as an example | 1 | low |
| A19 | `Infrastructure/Pdf/LabelRenderer.cs:75,167` | Product labels print fixed tokens « LOT » / « EXP » and an ISO date, not localised | 1 | low |

Product name: « MedicalDentaire » appears only in technical identifiers (namespaces, JWT issuer / audience, data-protection application name, Serilog property, embedded resource prefix). No user-visible occurrence was found in the frontend, messages, PDFs or e-mails.

## B. Rule 3: Products / Stock / Receipt / Scan engine

| Capability | Status | Evidence |
|---|---|---|
| Grid variants (size × colour) and variant attributes | partial | `ProductVariant.Attributes` is free jsonb (`Products.cs:50`, API accepts a dictionary in `Application/Catalog/Products.cs:16,196`), but the product page always sends `attributes: null` (`products/[id]/page.tsx:82`); no attribute definitions, no size grids, no matrix generation |
| Tracking none / lot / lot + expiry / serial | present | `TrackLots`, `TrackExpiry`, `TrackSerials` per product (`Products.cs:31-33`); `Lot` with optional expiry and `SerialNumber` (`Domain/Stock/Stock.cs`); used in receipt, delivery and POS |
| FEFO vs FIFO choice | partial | Always FEFO, FIFO only as tie-break for lots without expiry (`Application/Sales/Deliveries.cs:121-123`, `Stock/StockEngine.cs:250`); no per-product or per-tenant rotation policy |
| Units and packagings with conversions | missing | One `UnitId` per product (`Products.cs:21`), `UnitOfMeasure` has only Code / Name (`Catalog/Reference.cs:5-8`); no packaging, no conversion factor, no purchase unit ≠ sale unit |
| Several barcodes per variant / per packaging | partial | Several `Barcode` rows per variant with symbology and source (`Products.cs:62-78`); no barcode per packaging (no packaging entity); UI forces `symbology: 'Ean13'` (`page.tsx:82`) |
| Supplier references | missing | Only `Manufacturer` / `ManufacturerRef` on the product and `BarcodeSource.Supplier`; no supplier ↔ variant link with the supplier's own code, price or pack size (`SupplierReference` in `Purchasing.cs:118,190` is the supplier's invoice / credit-note number) |
| GS1 2D parsing | partial | `frontend/src/lib/scan/gs1.ts`: AIs 01, 10, 11, 15, 17, 21 with FNC1 and symbology prefix handling; stops at any other AI (no 30 / 37 quantity, 310x weight, 392x price, 240 / 241 references) |
| Variable-weight / variable-price codes (prefix 2) | missing | No parsing of in-store prefix-2 codes; prefix 20-29 is reserved for internal EAN-13 generation (`CompanyProfile.InternalBarcodePrefix`, `Application/Settings/ReferenceData.cs:31`), which would collide with scale codes |
| Service products (not stocked) | partial | No product type; the delivery fee is a regular product with tracking off (`Seeding/DemoSeeder.Deliveries.cs:30-45`) and relies on invoice lines not moving stock; orders / deliveries would still try to reserve and ship it |
| Kits / bundles | missing | No component / bill-of-materials entity, no explosion at delivery or POS |
| Collections and seasons | missing | Product has only Category (tree) and Brand (`Products.cs:17-20`); no collection, season or year attribute |

## C. Rule 4: features switchable per tenant

| Feature | What exists | Gap |
|---|---|---|
| Generic mechanism | `Tenant.PlanCode` reserved, unused (`Domain/Tenancy/Tenant.cs:7,22`) | No tenant feature table, no API guard, navigation gated by permissions only (`frontend/src/lib/navigation.ts`) |
| Deliveries (shipments, routes, carriers, remittances) | Permissions `Deliveries.*`; `DeliverySettings` holds only the fee product | Always on |
| POS / cash | Permission `Cash.Pos` | Always on |
| Lots / expiry / serials | Per-product flags | No tenant-level switch; screens and PDF columns always show lot / expiry / serial |
| Morocco compliance | `AccountingSettings.StampDutyEnabled` | ICE / IF / RC / Patente / CNSS, 69-21, CGNC, DGI fields, amount in words always on |
| Public site | `ShowcaseSite.IsPublished` | Effectively a switch, but not tied to a plan |
| E-mail | `MailSettings.Enabled` | Configuration switch, not a plan feature |
| Accounting export / reports | Permissions only | Always on |
| WooCommerce (Phase 2) | Not built | Must be designed as a switchable feature from the start |

## D. Rule 5: tenant isolation and audit trail

- **Query filter**: named filter `Tenant` on every `ITenantOwned` entity (`Infrastructure/Persistence/AppDbContext.cs:118`), soft-delete filter separate; inserts stamped with the current tenant and fail closed when none (`AppDbContext.cs:211-222`). Composite indexes start with `tenant_id`.
- **Unfiltered lookups (`IgnoreQueryFilters(Tenant)`)**: sign-in and refresh by global e-mail (`Identity/AuthService.cs:33,70,98,131`), mail queue worker (`Mail/MailQueue.cs:63`, then each e-mail handled in its own tenant), demo seeder, and public files (`Api/Endpoints/ShowcaseEndpoints.cs:41`). All are intentional.
- **Follow-up (low)**: the public-file endpoint serves any tenant's `IsPublic` file by id from any host; scoping it to the host's tenant would be stricter.
- **Follow-up (low)**: no automated guard (test or analyser) against new `IgnoreQueryFilters(Tenant)` call sites.
- **Audit, automatic**: every `TenantEntity` is `IAuditable`; `AuditCollector` writes old → new values of changed columns in the same transaction, secrets redacted (`Persistence/AuditCollector.cs:12-24`); about 28 Application files add explicit business events through `IAuditTrail`.
- **Audit, not covered**: `StockMovement` / `StockLevel` (movements are immutable and are their own trail; levels are derived), `OutboundEmail` (has its own status history), `Tenant` / `TenantDomain` (rows skipped when there is no tenant id). Acceptable today; the super-admin of Phase 3 will need its own trail.
- **Audit, reads / exports**: exports and PDF downloads are not audited; to decide when plans and data-protection requirements are set.

## Proposed lots

| Lot | Covers |
|---|---|
| SAAS-01 Sector templates as seed data | A7, A14 (sector part), A16, A17 |
| SAAS-02 Sector-neutral texts and ERP branding | A1 (UI part), A4, A5, A8, A18 |
| SAAS-03 E-mail and document templates and languages | A3, A9, A10 (EN, captions), A19 |
| SAAS-04 Configurable customer segments | A2 |
| SAAS-05 Tenant feature flags | C (all rows), A1 (regulatory fields behind a feature) |
| SAAS-06 Country compliance pack (Morocco switchable) | A10 (legal formula), A11, A12, A13, A14 (country part), A15 |
| SAAS-07 Expiry alert horizons and tracking defaults per tenant | A6, A7 (setting part) |
| SAAS-08 Units and packagings with conversions | B units / packagings, B barcodes per packaging |
| SAAS-09 Variant attributes and grid variants | B grid variants |
| SAAS-10 Service products and kits | B service products, B kits |
| SAAS-11 Barcodes: supplier references, scale codes, extended GS1 | B supplier references, B GS1, B variable weight / price, B symbology |
| SAAS-12 Stock rotation policy (FEFO / FIFO) | B FEFO vs FIFO |
| SAAS-13 Collections and seasons | B collections / seasons |
| SAAS-14 Isolation and audit guards | D follow-ups |
