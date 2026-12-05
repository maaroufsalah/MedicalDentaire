# Data model

PostgreSQL, EF Core code-first. This file lists entities and relations; column details live in the EF configurations (`backend/src/MedicalDentaire.Infrastructure/Persistence/Configurations`).

## 0. Conventions

- **Keys**: `Guid` v7 generated in the app. Human-readable numbers (`FA-2026-00042`) are separate columns, unique per `(TenantId, DocumentType)`.
- **Tenancy**: every business table has `tenant_id uuid NOT NULL`; every composite index and unique constraint includes `tenant_id` (three deliberate global exceptions: `users.normalized_user_name` — the sign-in e-mail is unique across the platform —, `tenant_domains.host`, `file_objects.storage_key`); EF named query filter `Tenant` (kept as a second line of defence).
- **Row-level security** (D141): every table with a `tenant_id` column has `ENABLE` + `FORCE ROW LEVEL SECURITY` and the policy `tenant_isolation` (`tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::uuid`, same `WITH CHECK`). The API connects as `medicaldentaire_<env>_app` (no `BYPASSRLS`) and sets `app.tenant_id` transaction-locally on every command; no tenant → no row, no insert. A migration that creates a tenant table must run `migrationBuilder.Sql(TenantRlsSql.ApplyPolicies)` (idempotent) — the integration test `Every_tenant_table_has_forced_row_level_security_and_the_policy` fails otherwise. Tables without `tenant_id`: `tenants`, `refresh_tokens` (hash only), Identity link tables (`user_roles`, `user_claims`, `user_logins`, `user_tokens`, `role_claims`) and the migration history. Cross-tenant questions asked before a tenant is known go through the `md_*` SECURITY DEFINER functions only (D145).
- **Composite tenant keys** (D142): every foreign key between two tenant tables is `(tenant_id, x_id) → (tenant_id, id)` over an alternate key `(tenant_id, id)` of the principal (generated from the model, `AppDbContext.ApplyTenantCompositeKeys`): a row can never reference another tenant's row, even if application code or the migration role tried.
- **Foreign keys**: all `ON DELETE RESTRICT`. Nothing cascades except owned child lines of a *draft* document (deleted through the aggregate, not the DB).
- **Soft delete** (`is_deleted`, `deleted_at`, `deleted_by`) for reference data only (products, variants, partners, warehouses, categories…). Never for documents or stock movements.
- **Validated documents are immutable**: they are cancelled by a credit note or an opposite stock movement, never edited or deleted.
- **Audit columns**: `created_at`, `created_by`, `updated_at`, `updated_by`; documents are also written to `audit_logs`.
- **Concurrency**: Postgres `xmin` on documents and `stock_levels`.
- **Numbers**: amounts `numeric(18,4)`, quantities `numeric(18,3)`; C# `decimal`; rounding `AwayFromZero` to 2 decimals on line totals, document totals are sums of rounded lines.
- **Dates**: `timestamptz` UTC; business dates (`document_date`, `expiry_date`) are `date`.
- **Statuses**: C# enums stored as strings; transitions are checked by the aggregate (`EnsureCanTransition`).
- snake_case names.

## 1. Platform & settings

| Entity | Fields / relations |
|---|---|
| `Tenant` (not filtered) | Name, Slug, Status, PlanCode? |
| `CompanyProfile` (1:1 Tenant) | LegalName, TradeName, ICE, IF, RC, Patente, CNSS, Address, City, Phone, Email, Website, BankName, Rib, LogoFileId? |
| `User` (Identity, Guid) | TenantId, Email (globally unique), FullName, PreferredLocale, PreferredTheme, IsActive |
| `Role` (Identity) | TenantId, Name, IsSystem; `RolePermission` (RoleId, Permission `Module.Action`) |
| `RefreshToken` | UserId, TokenHash, ExpiresAt, CreatedAt, UserAgent, Ip |
| `TaxRate` | Code, Rate (20/14/10/7/0), Name, IsDefault, IsActive |
| `PaymentTerm` | Name, Days, EndOfMonth |
| `DocumentSequence` | TenantId, DocumentType, Year, Prefix, NextNumber, Padding — unique (tenant, type, year); incremented under row lock → gapless |
| `AuditLog` | TenantId, UserId?, Action, EntityType, EntityId, Changes (jsonb), Ip, UserAgent, At |
| `StoredFile` | Key, FileName, ContentType, Size |
| `AccountingSettings` (1:1 tenant, COMPTA-MA-01) | StampDutyEnabled, StampDutyRate, StampDutyRounding (Cent, DirhamUp, DirhamNearest), StampDutyMinimum?, StampDutyChargedToCustomer, DefaultPaymentDays (69-21), AgingBuckets `int[]`, LateFineFirstMonthRate, LateFineNextMonthRate, VatRegime (Debits, Encaissements), DeductibleVatOnPayment, LockDate? (period close, D74), xmin |
| `AccountMapping` | Key (`customers`, `vat.collected.20`, `payment.Cash`, `journal.sales`…), Account — unique (tenant, key); CGNC defaults seeded (D75) |
| `PeriodClosure` | Action (Close, Reopen), PreviousLockDate?, LockDate?, Reason?, UserId, At — history of the lock date |

## 2. Catalogue

```
Category(tree) ┐
Brand ─────────┼─< Product 1─< ProductVariant 1─< Barcode
Unit ──────────┤                    │ 1─< Lot 1─< SerialNumber (Lot optional)
TaxRate ───────┘                    └─< PriceListItem >─ PriceList
```

| Entity | Fields / relations |
|---|---|
| `Category` | Name, NameAr?, ParentId? → Category |
| `Brand` | Name |
| `Unit` | Code, Name |
| `Product` | Name, NameAr?, Description, CategoryId → Category, BrandId? → Brand, UnitId → Unit, TaxRateId → TaxRate, Manufacturer?, ManufacturerRef?, DeviceClass?, RegistrationNumber?, TrackLots, TrackExpiry, TrackSerials (**true by default**), IsActive |
| `ProductVariant` | ProductId → Product, **Sku unique (tenant, sku)**, Name (e.g. "Taille M"), Attributes (jsonb `{taille: "M"}`), PurchasePrice, SalePrice (default HT), AverageCost (CUMP), MinStock, MaxStock, IsActive |
| `Barcode` | VariantId → ProductVariant, **Code unique (tenant, code)**, Symbology (Ean13, Ean8, UpcA, Code128, Gs1), Source (Supplier, Internal), IsPrimary |
| `PriceList` | Code, Name, IsDefault |
| `PriceListItem` | PriceListId → PriceList, VariantId → ProductVariant, PriceHt, MinQuantity — unique (tenant, list, variant, minQty) |

Internal EAN-13: prefix `2` + digit 0–9 (configurable, default `21`) + 10-digit counter + check digit.

## 3. Partners

| Entity | Fields / relations |
|---|---|
| `Customer` | Code, Name, CustomerType (DentalOffice, Doctor, Clinic, Laboratory, Reseller, Individual), PriceListId? → PriceList (default from type), PaymentTermId? → PaymentTerm, ICE, IF, RC, Email, Phone, CreditLimit, IsActive |
| `CustomerTypePriceList` | CustomerType, PriceListId → PriceList |
| `Supplier` | Code, Name, PaymentTermId?, ICE, IF, RC, Email, Phone, IsActive |
| `Contact` | CustomerId? / SupplierId? (exactly one, check constraint), Name, Role, Phone, Email |
| `Address` | CustomerId? / SupplierId?, Kind (Billing, Shipping, Other), Line1, Line2, City, PostalCode, Country |

Balances are computed (invoices − credit notes − allocations), never stored.

## 4. Stock

| Entity | Fields / relations |
|---|---|
| `Warehouse` | Code, Name, Address, IsDefault |
| `Location` | WarehouseId → Warehouse, Code (unique per warehouse), Kind (Storage, Receiving, Quarantine, Shipping), IsDefault |
| `Lot` | VariantId → ProductVariant, LotNumber, ExpiryDate?, Status (Active, Blocked) — **unique (tenant, variant, lot_number)** |
| `SerialNumber` | VariantId → ProductVariant, LotId? → Lot, Serial, Status (InStock, Reserved, Delivered, Returned, Scrapped), LocationId? → Location (current) — **unique (tenant, variant, serial)** |
| `StockMovement` (**immutable**) | VariantId, LotId?, SerialNumberId?, FromLocationId?, ToLocationId?, Quantity (> 0), UnitCost, Type (Receipt, Delivery, TransferOut/TransferIn → single row with From+To, Adjustment, InventoryGain, InventoryLoss, SupplierReturn, CustomerReturn, PosSale), SourceDocumentType, SourceDocumentId, SourceLineId?, OccurredAt, UserId, Reason? |
| `StockLevel` | VariantId, LotId?, LocationId, OnHand, Reserved — unique (tenant, variant, location, lot); updated **in the same transaction** as each movement |
| `StockAdjustment` + lines | WarehouseId, Reason, Status (Draft, Validated) |
| `StockTransfer` + lines | FromWarehouseId, ToWarehouseId, Status |
| `InventoryCount` + lines | WarehouseId, Scope (Full, Partial), Status (Open, Validated, Cancelled); line: VariantId, LotId?, LocationId, ExpectedQty (frozen), CountedQty |

Rules: a movement row has `From` only (exit), `To` only (entry) or both (transfer). Available = OnHand − Reserved. FEFO ordering by expiry; expired lots cannot leave stock for a sale (domain rule). Triggers block UPDATE/DELETE on `stock_movements`.

## 5. Purchasing & receipt

```
PurchaseOrder 1─< PurchaseOrderLine
GoodsReceipt(→ Supplier, Warehouse, PurchaseOrder?) 1─< GoodsReceiptLine(→ PurchaseOrderLine?, Variant, Lot?, Location) >─< SerialNumber
SupplierInvoice 1─< SupplierInvoiceLine(→ GoodsReceiptLine?)
SupplierReturn(→ GoodsReceipt) 1─< SupplierReturnLine(→ GoodsReceiptLine)
SupplierCreditNote(→ Supplier, SupplierInvoice?, SupplierReturn?) 1─< SupplierCreditNoteLine(→ GoodsReceiptLine?)
SupplierCreditAllocation(→ SupplierCreditNote, SupplierInvoice)
PurchasePriceVariance(→ Variant, GoodsReceipt?, GoodsReceiptLine?, SupplierInvoice?, SupplierCreditNote?)
```

| Entity | Fields |
|---|---|
| `PurchaseOrder` | Number, SupplierId, WarehouseId, Status (Draft, Confirmed, PartiallyReceived, Received, Closed, Cancelled), OrderDate, ExpectedDate, totals |
| `PurchaseOrderLine` | VariantId, Quantity, ReceivedQuantity, UnitPriceHt, DiscountPercent, TaxRate, totals |
| `GoodsReceipt` | Number, SupplierId, WarehouseId, PurchaseOrderId? (null = without order, permission `Purchasing.ReceiveWithoutOrder`), Status (Draft, Validated, Cancelled), ReceiptDate, SupplierDeliveryRef, Notes |
| `GoodsReceiptLine` | PurchaseOrderLineId?, VariantId, ExpectedQuantity, ReceivedQuantity, AcceptedQuantity, LotNumber/ExpiryDate → LotId (resolved at validation), LocationId, UnitCost, DiscrepancyType (None, Missing, Excess, Damaged, NonCompliant), DiscrepancyReason?, PhotoFileId?; serials via join table `goods_receipt_line_serials` |
| `SupplierInvoice` + lines | Number (internal), SupplierRef, InvoiceDate, DueDate, Status (Draft, Validated, PartiallyPaid, Paid, Cancelled), PaidAmount, CreditedAmount (supplier credit notes applied); Balance = TotalTtc − Paid − Credited; line → GoodsReceiptLine? |
| `SupplierCreditNote` + lines | Number (prefix AVF, `DocumentType.SupplierCreditNote`), SupplierId, Type (Return, Discount), Status (Draft, Validated, Cancelled), SupplierReference, Reason, SupplierInvoiceId?, SupplierReturnId? (unique while not cancelled), ValidatedAt, totals, AllocatedAmount; Available = TotalTtc − Allocated; line → GoodsReceiptLine? |
| `SupplierCreditAllocation` | SupplierCreditNoteId, SupplierInvoiceId, Amount (> 0), AllocationDate |
| `PurchasePriceVariance` | VariantId, GoodsReceiptId?, GoodsReceiptLineId?, SupplierInvoiceId?, SupplierCreditNoteId?, VarianceDate, Quantity, StockQuantity (part still in stock), UnitDifference, StockAdjustment (CUMP revaluation), Amount (variance = Quantity × UnitDifference − StockAdjustment), AverageCostBefore/After |
| `SupplierReturn` + lines | GoodsReceiptId, Reason, Status; line → GoodsReceiptLine, Quantity, LotId?, serials |

Receipt validation (one transaction): lots/serials created → `StockMovement` (Receipt, To = location) → `StockLevel` → CUMP `(Q×C + q×c)/(Q+q)` on the variant → PO line `ReceivedQuantity` and PO status → audit → labels suggested.

Cost known after the receipt (supplier invoice at another price, discount credit note, D56): units still in stock `s = min(q, accepted − returned, lot/variant on hand)`; new CUMP `(Q×C + s×d)/Q` (≥ 0); `StockAdjustment = (C' − C) × Q`; the rest is a `PurchasePriceVariance.Amount`.

## 6. Sales

```
Quote 1─< QuoteLine
SalesOrder(→ Quote?) 1─< SalesOrderLine(→ QuoteLine?)
DeliveryNote(→ SalesOrder) 1─< DeliveryNoteLine(→ SalesOrderLine, Lot?, serials)
Invoice 1─< InvoiceLine(→ DeliveryNoteLine?)
CreditNote(→ Invoice) 1─< CreditNoteLine(→ InvoiceLine)
```

Every document line: VariantId, Description, Quantity, UnitPriceHt, DiscountPercent, TaxRate, TotalHt, TotalTax, TotalTtc. Every document header: Number, CustomerId, DocumentDate, Status, totals HT / TVA / TTC, Notes.

| Document | Statuses | Notes |
|---|---|---|
| Quote | Draft, Sent, Accepted, Rejected, Expired, Converted | → order (full) |
| SalesOrder | Draft, Confirmed, PartiallyDelivered, Delivered, Invoiced, Cancelled | Confirmation reserves stock; `Channel` (Direct, Pos, WooCommerce); `CreditOverrideReason` (credit limit forced at confirmation, D59) |
| DeliveryNote | Draft, Validated, Cancelled | Partial quantities; lot/serial per line; validation = movements + release reservation |
| Invoice | Draft, Issued, PartiallyPaid, Paid, Cancelled | Number assigned at issue (gapless); immutable once issued; DGI fields: Uuid, DgiStatus, UblXml? |
| CreditNote | Draft, Issued, Cancelled | Optional restock (CustomerReturn movement); AllocatedAmount (applied to invoices, rows in `CreditNoteAllocation`), RefundedAmount (paid back by outgoing payments); Available = TotalTtc − Allocated − Refunded (D62) |

`CreditNoteAllocation`: CreditNoteId, InvoiceId, Amount, AllocationDate. Customer outstanding (encours) for the credit limit: see D58.

## 6b. DGI e-invoice readiness (COMPTA-MA-01, D76 — UBL 2.1 not implemented)

| UBL need | Present | Missing / to add |
|---|---|---|
| Seller identity | `company_profiles`: legal name, ICE, IF, RC, patente, CNSS, address, city, capital, currency | country code field (assumed MA) |
| Buyer identity | `customers`: name, ICE, IF, RC, city; addresses in `addresses` | structured billing address copied on the invoice; country code |
| Invoice header | number (gapless), document_date (issue), due_date (always set, D72), uuid, dgi_status, dgi_reference, totals HT/TVA/TTC | invoice type code (380 invoice / 381 credit note: derivable, not stored), payment terms text and payment means code on the invoice, buyer order reference |
| Lines | description, quantity, unit price HT, discount %, VAT rate, line totals | unit of measure code (UN/ECE rec. 20), VAT category / exemption reason for 0 % lines |
| VAT breakdown | per rate from the lines (as printed) | — |
| Credit notes | `credit_notes.invoice_id` → original invoice, reason | — |
| Payments | `payments` (means, dates) linked by allocations | — |
| Transmission | — | stored UBL XML, signature, QR code, DGI acknowledgement history |

## 7. Payments & cash

| Entity | Fields / relations |
|---|---|
| `Payment` | Number, Direction (In, Out), CustomerId? / SupplierId?, Method (Cash, Transfer, Cheque, Card, CashOnDelivery), Amount, PaymentDate, Reference, ChequeDueDate?, CashSessionId? → CashSession, Status (Validated, Cancelled), StampDuty + StampDutyChargedToCustomer (droit de timbre of a cash collection, apart from Amount; drawer = Amount + duty when charged, D71) |
| `PaymentAllocation` | PaymentId, exactly one of InvoiceId / SupplierInvoiceId / CreditNoteId (refund of customer credit, outgoing payment), Amount |
| `CashRegister` | Code, Name, WarehouseId → Warehouse, IsActive |
| `CashSession` | CashRegisterId, OpenedBy, OpenedAt, OpeningFloat, ClosedBy?, ClosedAt?, ExpectedAmount, CountedAmount?, Difference?, Status (Open, Closed) — one open session per register |
| `CashMovement` | CashSessionId, Type (Sale, Collection, Expense, CashIn, CashOut, Refund…), Amount (signed), PaymentId?, Reason, At, UserId |

POS sale = SalesOrder (Channel Pos) + Invoice + DeliveryNote validated immediately + Payment(s) + CashMovement, in one transaction.

## 7b. Deliveries (LIV-01)

- `carriers` (reference, soft delete): name (unique per tenant), phone, tracking_url_template (`{tracking}`), default_fee, cod_commission_percent/fixed/min, adapter_key (`manual`), is_active.
- `delivery_settings` (one per tenant): fee_variant_id (catalogue item used for billable delivery fees).
- `shipments` (EXP-…): customer, status, mode (Driver/Carrier), driver_id → users, carrier_id, tracking_number, delivery address (address_line1/2, city, postal_code), contact_name/phone, scheduled_date + time_slot, route_order, parcels, weight_kg, delivery_fee (HT) + fee_billable, cod_amount, collected_amount/method/reference, receiver_name, signature_file_id / photo_file_id → stored_files, delivered_at, failure_reason, cod_remittance_id, notes, xmin version.
- `shipment_delivery_notes` (shipment ↔ delivery note), `shipment_events` (status history: status, at, user_id, note).
- `cod_remittances` (RDF-…): mode, driver_id / carrier_id, status Draft/Validated/Cancelled, cash_session_id, reference, totals (expected, fees, remitted, difference), validated_at/by. `cod_remittance_lines`: shipment_id, expected, carrier_fee, remitted, difference, difference_reason, payment_id.
- `invoice_lines.shipment_id`: the billable delivery-fee line of a shipment. `delivery_notes.status` gains `Returned`.
- `outbox_messages` (transactional outbox, all modules): type, payload jsonb, occurred_at, processed_at, attempts, error.

## 7c. E-mails and customer reminders (MAIL-01)

- `mail_settings` (one per tenant, created on first save): enabled (false by default), host, port, security (None/StartTls/Ssl), username, password_protected (ASP.NET Core Data Protection payload, never returned, redacted from the audit trail), sender_name, sender_address, reply_to, dunning_level_days int[] (default {0,15,30}), xmin version.
- `mail_templates`: key (`Quote`, `Invoice`, `CreditNote`, `CustomerStatement`, `PurchaseOrder`, `Dunning.1`…`Dunning.5`) × language (Fr/Ar), subject, body. Only overrides are stored; a missing row = built-in default. Unique (tenant, key, language).
- `outbound_emails` (queue + history, not in the automatic change trail): purpose (Document/Dunning/Test), partner_id, language, dunning_level, to / cc (comma-separated), subject, body, status Queued/Sent/Failed, attempts, last_error, next_attempt_at, created_at/by, sent_at. Index (status, next_attempt_at) for the worker.
- `outbound_email_attachments`: file_name, content_type, content bytea (the rendered PDF; emptied once sent, the name stays).
- `outbound_email_documents`: (document_type, document_id) of each document an e-mail is about — the document history and the last reminder level per invoice read it (a reminder links every invoice it lists; a statement links the customer id).

## 8. WooCommerce (Phase 2 — designed, not built)

`WooStore` (encrypted keys, price mode TTC/HT, warehouses), `WooProductMap`, `WooCustomerMap`, `WooOrderMap`, `InboxMessage` (idempotency key), `OutboxMessage`, `SyncLog`. See ARCHITECTURE §5.

## 9. Traceability

Lot recall: from a lot number or serial → receipt(s) and supplier (movements type Receipt), remaining stock (`stock_levels`), customers delivered (movements type Delivery/PosSale → delivery note → customer), exportable to Excel.
Expiry alerts at J-90 / J-30 / J-0.
