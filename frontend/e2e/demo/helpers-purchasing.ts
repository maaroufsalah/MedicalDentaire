import { expect, type Locator, type Page } from '@playwright/test';
import { amount, choose, labelRe, m, main, row, scan } from './demo-helpers';

/**
 * Helpers of the purchasing, reception and stock modules (05–07). Several of these screens put a plain <Label>
 * next to their control without wiring them (document headers, receipt lines, stock operations), so the
 * control is reached through the label's parent block instead of getByLabel.
 */

/** Money as the app prints it in headers and totals (fr-FR currency, MAD). */
export const money = (value: number) =>
  new Intl.NumberFormat('fr-FR', { style: 'currency', currency: 'MAD', numberingSystem: 'latn' }).format(value);

/** Quantity as the app prints it (up to three decimals, Western digits). */
export const qty = (value: number) => new Intl.NumberFormat('fr-FR', { maximumFractionDigits: 3, numberingSystem: 'latn' }).format(value);

/** The block around an unwired label (label + its control). */
export const labelled = (scope: Page | Locator, label: string) =>
  scope.locator('label').filter({ hasText: labelRe(label) }).first().locator('xpath=..');

/** Picks a stock location (« A-01 ») in a location select; the option also shows the location name. */
export async function chooseLocation(page: Page, trigger: Locator, code: string) {
  await trigger.click();
  // Code then name in two spans: "A-01" must not match "A-010", hence the lookahead.
  await page.getByRole('option').filter({ hasText: new RegExp(`^\\s*${code}(?![0-9])`) }).click();
  await expect(trigger).toContainText(code);
}

// ── Priced lines (orders, invoices, credit notes) ──────────────────────────────────────────────────────────────────

/** Body rows of the lines table for a SKU (the description is an input: the SKU is the visible text). */
export const lineRows = (page: Page, sku: string) => main(page).locator('tbody tr').filter({ hasText: sku });

/** Editable line inputs, in column order: description, quantity, unit price HT, discount. */
const QTY = 1;
const PRICE = 2;

export async function setLine(line: Locator, values: { quantity?: number; price?: number }) {
  const boxes = line.getByRole('textbox');
  if (values.quantity !== undefined) await boxes.nth(QTY).fill(String(values.quantity));
  if (values.price !== undefined) await boxes.nth(PRICE).fill(String(values.price));
}

/** Value cell of a totals row in the lines footer (« Total HT », « TVA », « Total TTC »). */
export const footerTotal = (page: Page, label: string) =>
  main(page).locator('tfoot tr').filter({ has: page.getByRole('cell', { name: new RegExp(`^\\s*${label}\\s*$`) }) }).getByRole('cell').nth(1);

export async function expectTotals(page: Page, ht: number, tax: number, ttc: number) {
  await expect(footerTotal(page, m('documents.totalHt'))).toHaveText(amount(ht));
  await expect(footerTotal(page, m('documents.totalTax'))).toHaveText(amount(tax));
  await expect(footerTotal(page, m('documents.totalTtc'))).toHaveText(money(ttc));
}

/** Adds a product to a document by scanning its EAN, as a hand scanner does. */
export async function scanToAdd(page: Page, ean: string, sku: string) {
  const before = await lineRows(page, sku).count();
  await scan(page, m('documents.scanToAdd'), ean);
  await expect(lineRows(page, sku)).toHaveCount(before + 1);
}

/** Status badge text in the page header (« Confirmée », « Validé »...). */
export const expectStatus = (page: Page, status: string) =>
  expect(main(page).getByText(new RegExp(`^\\s*${status}\\s*$`)).first()).toBeVisible();

/** Opens a document from its list by the partner name (fresh tenant: one document per partner and type). */
export async function openFromList(page: Page, partner: string, status?: string) {
  let line = row(page, partner);
  if (status) line = line.filter({ hasText: status });
  await expect(line.first(), `no document for ${partner}${status ? ` in status ${status}` : ''}: run the previous modules first.`).toBeVisible();
  await line.first().click();
}

// ── Goods receipt (one card per receipt line) ─────────────────────────────────────────────────────────────────────

/** Receipt line card of a product, narrowed to a lot when the product has several lines. */
export function receiptCard(page: Page, sku: string, lot?: string) {
  const card = main(page).locator('[data-slot="card"]').filter({ hasText: sku });
  // The lot is an uncontrolled input: its value is reflected in the `value` attribute, not in the text.
  return lot ? card.filter({ has: page.locator(`input[value="${lot}"]`) }) : card;
}

/** Big figure under a caption in a receipt card (« Attendu », « Reçu » once validated). */
export const cardFigure = (card: Locator, caption: string) => card.getByText(caption, { exact: true }).locator('xpath=..');

/** Scans on the receipt page and waits for the server to record it. */
export async function receiptScan(page: Page, code: string) {
  const recorded = page.waitForResponse((r) => r.url().endsWith('/scan') && r.request().method() === 'POST');
  await scan(page, m('purchasing.receipts.scan'), code);
  const response = await recorded;
  expect(response.ok(), `scan ${code}: HTTP ${response.status()}`).toBeTruthy();
}

/** Receipt line inputs save on blur: types, leaves the field, waits for the line update. */
export async function blurSave(page: Page, input: Locator, value: string | number) {
  const saved = page.waitForResponse((r) => r.request().method() === 'PUT' && /\/purchasing\/receipts\/[^/]+\/lines\//.test(r.url()));
  await input.fill(String(value));
  await input.press('Tab');
  const response = await saved;
  expect(response.ok(), `receipt line update: HTTP ${response.status()}`).toBeTruthy();
}

/** « Reçu » input of a draft receipt card (the caption is a plain div above it). */
export const receivedInput = (card: Locator) => cardFigure(card, m('purchasing.received')).getByRole('textbox');

/** Sets the discrepancy type of a receipt line (select saves on change). */
export async function setDiscrepancy(page: Page, card: Locator, type: string) {
  const saved = page.waitForResponse((r) => r.request().method() === 'PUT' && r.url().includes('/lines/'));
  await choose(page, labelled(card, m('purchasing.receipts.discrepancy')).getByRole('combobox'), m(`purchasing.discrepancies.${type}`));
  expect((await saved).ok()).toBeTruthy();
}

// ── Stock levels (Stock › Niveaux de stock) ──────────────────────────────────────────────────────────────────────

/** Columns of the levels table for a user who sees the valuation (Stock.ViewValuation). */
const LEVEL = { onHand: 1, reserved: 2, available: 3, cump: 5, value: 6 } as const;

export async function expectLevel(page: Page, sku: string, e: { onHand?: number; reserved?: number; available?: number; cump?: number; value?: number }) {
  const cells = row(page, sku).getByRole('cell');
  if (e.onHand !== undefined) await expect(cells.nth(LEVEL.onHand), `${sku} physique`).toHaveText(qty(e.onHand));
  if (e.reserved !== undefined) await expect(cells.nth(LEVEL.reserved), `${sku} réservé`).toHaveText(qty(e.reserved));
  if (e.available !== undefined) await expect(cells.nth(LEVEL.available), `${sku} disponible`).toHaveText(qty(e.available));
  if (e.cump !== undefined) await expect(cells.nth(LEVEL.cump), `${sku} CUMP`).toHaveText(amount(e.cump));
  if (e.value !== undefined) await expect(cells.nth(LEVEL.value), `${sku} valeur`).toHaveText(amount(e.value));
}

/** « Valeur du stock (CUMP) » card above the levels table. */
export const expectStockValue = (page: Page, total: number) =>
  expect(main(page).getByText(m('stock.stockValue'), { exact: true }).locator('xpath=..')).toContainText(money(total));

// ── PDF ───────────────────────────────────────────────────────────────────────────────────────────────────────────

/**
 * Clicks a print control and checks the PDF the API returns; the tab the app opens for it is closed right away
 * so it does not end up in the video (nothing is downloaded).
 */
export async function expectPdf(page: Page, matches: (url: string) => boolean, click: () => Promise<unknown>) {
  const pdf = page.waitForResponse((r) => matches(r.url()));
  const popup = page.context().waitForEvent('page', { timeout: 15_000 }).catch(() => null);
  await click();
  const response = await pdf;
  expect(response.ok(), `PDF: HTTP ${response.status()}`).toBeTruthy();
  expect(response.headers()['content-type']).toContain('application/pdf');
  expect((await response.body()).subarray(0, 5).toString()).toBe('%PDF-');
  await (await popup)?.close();
}
