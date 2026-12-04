// Data of docs/recette/SCENARIO.md shared by several demo modules. Keep both in sync: the guide quotes these values.

export const PRODUCTS = {
  gants: { name: 'Gants nitrile M (boîte de 100)', sku: 'GNT-NIT-M', ean: '6119876500010', tracking: 'lot', vat: 'TVA 20 %', price: 60, category: 'Consommables', unit: 'Boîte' },
  articaine: { name: 'Articaïne 4 % adrénalinée (boîte de 50 carpules)', sku: 'ART-4-50', ean: '6119876500027', tracking: 'lot', vat: 'TVA 7 %', price: 260, category: 'Anesthésie', unit: 'Boîte' },
  thermometre: { name: 'Thermomètre infrarouge sans contact', sku: 'THERM-IR', ean: '6119876500034', tracking: 'serial', vat: 'TVA 20 %', price: 450, category: 'Diagnostic', unit: 'Pièce' },
} as const;

/** Price lists with their quantity breaks (minimum quantity → unit price HT). */
export const PRICE_LISTS = [
  {
    code: 'CAB', name: 'Cabinets', customerType: 'DentalOffice',
    prices: [
      { product: PRODUCTS.gants, from: 1, price: 60 }, { product: PRODUCTS.gants, from: 10, price: 55 }, { product: PRODUCTS.gants, from: 50, price: 50 },
      { product: PRODUCTS.articaine, from: 1, price: 260 }, { product: PRODUCTS.thermometre, from: 1, price: 450 },
    ],
  },
  {
    code: 'CLI', name: 'Cliniques', customerType: 'Clinic',
    prices: [
      { product: PRODUCTS.gants, from: 1, price: 55 }, { product: PRODUCTS.gants, from: 50, price: 50 },
      { product: PRODUCTS.articaine, from: 1, price: 240 }, { product: PRODUCTS.thermometre, from: 1, price: 420 },
    ],
  },
] as const;

export const SUPPLIER = { name: 'DentaPro SARL', ice: '003456789000045', city: 'Casablanca', term: '60 jours' } as const;

export const CUSTOMERS = [
  { name: 'Cabinet Dr Benali', type: 'DentalOffice', term: '30 jours', creditLimit: 5000 },
  { name: 'Clinique Atlas', type: 'Clinic', term: '60 jours', creditLimit: 20000 },
] as const;

// ─── Modules 05–07 (achats, réception, stock) — SCENARIO.md §5–§7 ───────────────────────────────────────────────────

/** Storage location of both receipts (the dock « QUAI » is only the default put-away proposal). */
export const PUT_AWAY = 'A-01';

/** CF-1 to DentaPro: quantity × unit price HT per product, totals as printed on the order. */
export const PURCHASE_ORDER = {
  lines: [
    { product: PRODUCTS.gants, quantity: 100, price: 40, ht: 4000 },
    { product: PRODUCTS.articaine, quantity: 20, price: 180, ht: 3600 },
    { product: PRODUCTS.thermometre, quantity: 5, price: 250, ht: 1250 },
  ],
  totalHt: 8850, totalTax: 1302, totalTtc: 10152,
} as const;

/** R1, partial: two glove lots (2 damaged boxes in the second), 18 of 20 anaesthetic boxes, 3 thermometers. */
export const RECEIPT_1 = {
  gants: [
    { lot: 'GNT-2702', expiry: '2027-02-28', received: 30, rejected: 0 },
    { lot: 'GNT-2709', expiry: '2027-09-30', received: 32, rejected: 2, reason: '2 boîtes écrasées à la livraison' },
  ],
  articaine: { lot: 'ART-2706', expiry: '2027-06-30', received: 18, reason: 'BL fournisseur : 20 annoncées, 18 livrées' },
  serials: ['TH-0001', 'TH-0002', 'TH-0003'],
  accepted: { gants: 60, articaine: 18, thermometre: 3 },
  remaining: { gants: 40, articaine: 2, thermometre: 2 },
} as const;

/** R2, the remainder of CF-1. */
export const RECEIPT_2 = {
  gants: { lot: 'GNT-2712', expiry: '2027-12-31', received: 40 },
  articaine: { lot: 'ART-2706', expiry: '2027-06-30', received: 2 },
  serials: ['TH-0004', 'TH-0005'],
} as const;

/** Stock per product after each step: quantity on hand, CUMP and value (HT). */
export const VALUATION = {
  afterR1: { gants: { qty: 60, cump: 40, value: 2400 }, articaine: { qty: 18, cump: 180, value: 3240 }, thermometre: { qty: 3, cump: 250, value: 750 }, total: 6390 },
  afterR2: { gants: { qty: 100, cump: 40, value: 4000 }, articaine: { qty: 20, cump: 180, value: 3600 }, thermometre: { qty: 5, cump: 250, value: 1250 }, total: 8850 },
  afterInvoice: { gants: { qty: 100, cump: 42, value: 4200 }, articaine: { qty: 20, cump: 180, value: 3600 }, thermometre: { qty: 5, cump: 250, value: 1250 }, total: 9050 },
} as const;

/** FF-1: the gloves invoiced 42,00 instead of 40,00 (+200,00 into the CUMP, all units still in stock). */
export const SUPPLIER_INVOICE = { reference: 'DP-2026-118', glovesPrice: 42, unitDifference: 2, totalHt: 9050, totalTax: 1342, totalTtc: 10392 } as const;

/** AF-1: discount of 100,00 HT on the anaesthetic, VAT 7 %; it settles FF-1. */
export const SUPPLIER_CREDIT = {
  reference: 'DP-AV-031', reason: 'Remise commerciale sur l\'articaïne', product: PRODUCTS.articaine, quantity: 1, price: 100,
  totalHt: 100, totalTax: 7, totalTtc: 107, supplierBalance: 10285,
} as const;

/** §7 stock operations. */
export const STOCK_OPS = {
  transfer: { product: PRODUCTS.gants, lot: 'GNT-2712', expiry: '2027-12-31', quantity: 10, from: 'A-01', to: 'A-02' },
  adjustment: { product: PRODUCTS.articaine, lot: 'ART-2706', expiry: '2027-06-30', quantity: -1, reason: 'Casse' },
  count: { product: PRODUCTS.gants, lot: 'GNT-2702', expiry: '2027-02-28', location: 'A-01', expected: 30, counted: 29 },
  expiringLot: 'GNT-2702',
  recallLot: 'ART-2706',
} as const;

// ─── Modules 08–12 (ventes, livraisons, paiements, caisse, analyse) — SCENARIO.md §8–§12 ─────────────────────────────

/** Lots of §6 as the pickers scan them (GS1: lot + DLC). */
export const SALE_LOTS = {
  gnt2702: { lot: 'GNT-2702', expiry: '2027-02-28' },
  gnt2709: { lot: 'GNT-2709', expiry: '2027-09-30' },
  gnt2712: { lot: 'GNT-2712', expiry: '2027-12-31' },
  art2706: { lot: 'ART-2706', expiry: '2027-06-30' },
} as const;

type Product = (typeof PRODUCTS)[keyof typeof PRODUCTS];
/** A priced sales line: quantity and the unit price HT the customer's list gives for that quantity. */
export type SaleLine = { product: Product; qty: number; price: number };

export const BENALI = CUSTOMERS[0];
export const ATLAS = CUSTOMERS[1];

/** §8 DV-1 → CC-1 → BL-1 → FA-1 (list « Cabinets »: gloves 55 from 10 boxes). */
export const SALE_1 = {
  lines: [
    { product: PRODUCTS.gants, qty: 20, price: 55 },
    { product: PRODUCTS.articaine, qty: 5, price: 260 },
    { product: PRODUCTS.thermometre, qty: 1, price: 450 },
  ] satisfies readonly SaleLine[],
  ht: 2850, tax: 401, ttc: 3251, dueInDays: 30,
  /** Stock right after the order is confirmed: physical / reserved / available. */
  reserved: { gants: [99, 20, 79], articaine: [19, 5, 14], thermometre: [5, 1, 4] },
  /** FEFO: the gloves come from the lot closest to its DLC. */
  picks: { gants: SALE_LOTS.gnt2702, articaine: SALE_LOTS.art2706, serial: 'TH-0001' },
  lotsAfter: { gants: 9, articaine: 14 },
} as const;

/** §8 AV-1: commercial gesture on FA-1, goods not returned. */
export const CREDIT_1 = { product: PRODUCTS.gants, qty: 2, reason: 'Geste commercial', ht: 110, tax: 22, ttc: 132, outstandingAfter: 3119 } as const;

/** §8 order refused by the credit limit (5 000): 3 119 + 4 942 = 8 061. */
export const OVER_LIMIT = {
  lines: [
    { product: PRODUCTS.thermometre, qty: 4, price: 450 },
    { product: PRODUCTS.articaine, qty: 10, price: 260 },
  ] satisfies readonly SaleLine[],
  ht: 4400, tax: 542, ttc: 4942, outstanding: 3119, total: 8061, limit: 5000,
} as const;

/** §8 CC-3 → BL → FA-2, within the limit. */
export const SALE_3 = {
  lines: [
    { product: PRODUCTS.thermometre, qty: 1, price: 450 },
    { product: PRODUCTS.articaine, qty: 2, price: 260 },
  ] satisfies readonly SaleLine[],
  ht: 970, tax: 126.4, ttc: 1096.4, serial: 'TH-0003', outstandingAfter: 4215.4,
} as const;

/** §9 CC-2 Clinique Atlas (list « Cliniques »: gloves 50 from 50 boxes), delivered by the company's driver, cash on delivery. */
export const SALE_2 = {
  lines: [
    { product: PRODUCTS.gants, qty: 50, price: 50 },
    { product: PRODUCTS.articaine, qty: 4, price: 240 },
    { product: PRODUCTS.thermometre, qty: 1, price: 420 },
  ] satisfies readonly SaleLine[],
  ht: 3880, tax: 651.2, ttc: 4531.2,
  /** FEFO split of the 50 boxes of gloves. */
  gloveLots: [{ ...SALE_LOTS.gnt2702, qty: 9 }, { ...SALE_LOTS.gnt2709, qty: 30 }, { ...SALE_LOTS.gnt2712, qty: 11 }],
  serial: 'TH-0002',
  stampDuty: 11.33, cash: 4542.53,
  address: { line1: '25 boulevard Zerktouni', city: 'Casablanca', contact: 'Dr Amina Kettani' },
  driver: 'Rachid Amrani',
} as const;

/** §10 Benali settles FA-1 (3 119,00 left) and FA-2 (1 096,40): a cheque, then cash with its stamp duty. */
export const BENALI_SETTLEMENT = {
  cheque: { amount: 3000, number: 'CHQ-0458721', allocations: [{ balance: 3119, allocated: 3000 }] },
  cash: { amount: 1215.4, stampDuty: 3.04, handedOver: 1218.44, allocations: [{ balance: 119, allocated: 119 }, { balance: 1096.4, allocated: 1096.4 }] },
} as const;

/** §11 counter sale at the base price (walk-in customer), mixed payment, closing short by 1,00. */
export const COUNTER = {
  register: 'CAISSE-1', openingFloat: 500, serial: 'TH-0004', gloves: 5,
  ht: 750, tax: 150, ttc: 900,
  card: 500, cashDue: 400, stampDuty: 1, cashGiven: 500, change: 99,
  expected: 901, counted: 900, difference: -1,
} as const;

/** §12 figures of the month. */
export const ANALYSIS = {
  revenueHt: 8340, cost: 6130, margin: 2210, marginRate: '26,5',
  top: [{ product: PRODUCTS.gants, revenue: 3790 }, { product: PRODUCTS.articaine, revenue: 2780 }, { product: PRODUCTS.thermometre, revenue: 1770 }],
  stock: [
    { product: PRODUCTS.gants, qty: 24, cump: 42, value: 1008 },
    { product: PRODUCTS.articaine, qty: 8, cump: 180, value: 1440 },
    { product: PRODUCTS.thermometre, qty: 1, cump: 250, value: 250 },
  ],
  stockValue: 2698, glovesLot: 'GNT-2712', lastSerial: 'TH-0005',
  vatCollected: { ht: 8340, tax: 1306.6 },
  /**
   * Deductible VAT is reported when the supplier invoice is paid (setting « Déduction au paiement », on by default, Moroccan
   * rule) and FF-1 is still unpaid at the end of the scenario: 0,00 this month. On the invoice basis it would be 1 342 − 7 = 1 335,00.
   */
  vatDeductible: { ht: 0, tax: 0, invoiceBasis: { ht: 8950, tax: 1335 } },
  stampDuty: { count: 3, total: 15.37, rows: [{ customer: BENALI.name, duty: 3.04 }, { customer: ATLAS.name, duty: 11.33 }] },
  /** Journal totals derived from the documents (invoice D 3421 TTC / C 7111 + 4455; credit notes reversed). */
  journals: { sales: 9910.6, purchases: 10499 },
  supplierBalance: 10285,
} as const;
