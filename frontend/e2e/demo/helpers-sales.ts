import { expect, type Locator, type Page } from '@playwright/test';
import { call, variantBySku } from '../helpers';
import { amount, confirmDialog, dialog, exact, gs1, m, main, openMenu, pickRemote, row, scan } from './demo-helpers';
import type { SaleLine } from './scenario';

/**
 * Helpers of the sales-side demo modules (08–12). Same rule as demo-helpers: everything a user does goes through
 * the screens; the API is only read, for figures no screen shows (noted where used).
 */

/** Date `days` from today, as the app stores it (todayIso() is UTC-based). */
export const isoInDays = (days: number) => new Date(Date.now() + days * 86_400_000).toISOString().slice(0, 10);

/** Fills the placeholders of a catalogue message ("{duty}", "{total}"...), for messages the app renders with values. */
export function format(message: string, values: Record<string, string | number>) {
  return Object.entries(values).reduce((text, [key, value]) => text.replace(`{${key}}`, String(value)), message);
}

/**
 * Control placed right after a plain label (sales editor, payment and shipment forms): these labels are not wired to
 * their control (RemoteSelect, Radix select), so the guide's wording is matched instead of a brittle position.
 */
export const labelled = (scope: Page | Locator, label: string) =>
  scope.locator(`xpath=.//label[normalize-space(.)="${label}"]/following-sibling::*[1]`);

/** Value tile next to its caption (accounting totals, cash session figures): caption and value share a parent. */
export const tile = (scope: Page | Locator, label: string) =>
  scope.locator(`xpath=.//div[normalize-space(.)="${label}"]/following-sibling::div[1]`).first();

/** Dashboard indicator card, found by its exact title. */
export const kpi = (page: Page, title: string) =>
  main(page).locator('[data-slot="card"]').filter({ has: page.getByText(title, { exact: true }) });

/** Clicks a header action of the current document, then accepts its confirmation ("Confirmer" unless told otherwise). */
export async function act(page: Page, label: string, confirmLabel: string | null = m('common.confirm')) {
  await main(page).getByRole('button', { name: exact(label) }).click();
  if (confirmLabel) await confirmDialog(page, confirmLabel);
}

/** Status badge of the open document (the header shows exactly one). */
export async function expectStatus(page: Page, status: string) {
  await expect(main(page).getByText(status, { exact: true }).first()).toBeVisible();
}

/** Picks the customer of a sales document (quote, order, invoice) through its searchable list. */
export async function pickCustomer(page: Page, name: string) {
  await pickRemote(page, labelled(main(page), m('sales.customer')), name);
  await expect(labelled(main(page), m('sales.customer'))).toContainText(name);
}

/** Line of the lines editor (quote, order, invoice, credit note) by product SKU. */
export const docLine = (page: Page, sku: string) => row(page, sku).first();

/**
 * Adds a product through « Ou choisir un produit… », types the quantity and waits for the price of the customer's list
 * (quantity breaks are re-resolved after the quantity changes), then checks the unit price and the line total HT.
 */
export async function addLine(page: Page, line: SaleLine) {
  const picker = main(page).getByRole('combobox').filter({ hasText: m('documents.addProduct') });
  await pickRemote(page, picker, line.product.sku, line.product.sku);
  const tr = docLine(page, line.product.sku);
  await expect(tr).toBeVisible();
  await tr.locator('input[id^="line-qty-"]').fill(String(line.qty));
  // Inputs of a line: description, quantity, unit price HT, discount.
  await expect(tr.getByRole('textbox').nth(2)).toHaveValue(String(line.price));
  await expect(tr).toContainText(amount(line.qty * line.price));
}

/** Footer totals of a lines editor. */
export async function expectTotals(page: Page, totals: { ht: number; tax: number; ttc: number }) {
  const total = (label: string) => main(page).getByRole('row').filter({ has: page.getByRole('cell', { name: exact(label) }) });
  await expect(total(m('documents.totalHt'))).toContainText(amount(totals.ht));
  await expect(total(m('documents.totalTax'))).toContainText(amount(totals.tax));
  await expect(total(m('documents.totalTtc'))).toContainText(amount(totals.ttc));
}

/** Code a picker scans: GS1 with lot and DLC for lot-tracked goods, with the serial for serial-tracked ones. */
export type PickCode = { ean: string; lot?: string; expiry?: string; serial?: string };

/** Scans one unit on the delivery note and waits for the server to record it (each scan picks one unit). */
export async function scanPick(page: Page, code: PickCode) {
  const picked = page.waitForResponse((r) => r.url().endsWith('/pick') && r.request().method() === 'POST');
  await scan(page, m('sales.deliveries.scanHint'), gs1(code));
  const response = await picked;
  expect(response.ok(), `pick ${gs1(code)}: HTTP ${response.status()}`).toBeTruthy();
}

export async function scanPicks(page: Page, code: PickCode, times: number) {
  for (let i = 0; i < times; i++) await scanPick(page, code);
}

/** Sum of « À livrer » over the delivery lines of a lot (a lot can sit on two shelves, A-01 and A-02). */
export async function toDeliverOfLot(page: Page, lot: string) {
  const inputs = row(page, lot).getByRole('textbox', { name: exact(m('sales.deliveries.toDeliver')) });
  await expect(inputs.first()).toBeVisible();
  let total = 0;
  for (const input of await inputs.all()) total += Number((await input.inputValue()).replace(',', '.'));
  return total;
}

/** Validates the open delivery note (all units scanned: no partial-delivery question). */
export async function validateDelivery(page: Page) {
  await act(page, m('common.validate'));
  await expectStatus(page, m('documents.statuses.Validated'));
}

/** Stock › Niveaux de stock: physique / réservé / disponible of a product. */
export async function expectLevel(page: Page, sku: string, onHand: number, reserved: number, available: number) {
  const box = main(page).getByPlaceholder(m('common.search'));
  await box.fill(sku);
  const line = row(page, sku);
  await expect(line).toHaveCount(1);
  const cells = line.getByRole('cell');
  await expect(cells.nth(1)).toHaveText(String(onHand));
  await expect(cells.nth(2)).toHaveText(String(reserved));
  await expect(cells.nth(3)).toHaveText(String(available));
}

/** Opens the per-lot detail of a product on the stock levels screen and checks a lot's physical quantity. */
export async function expectLot(page: Page, sku: string, lot: string, onHand: number) {
  await main(page).getByPlaceholder(m('common.search')).fill(sku);
  await expect(row(page, sku)).toHaveCount(1);
  await row(page, sku).click();
  const sheet = dialog(page);
  // Columns of the detail: entrepôt, emplacement, lot, DLC, physique, réservé.
  const lines = sheet.getByRole('row').filter({ hasText: lot });
  await expect(lines.first()).toBeVisible();
  let total = 0;
  for (const line of await lines.all()) total += Number(await line.getByRole('cell').nth(4).innerText());
  expect(total, `${sku} lot ${lot}`).toBe(onHand);
  return sheet;
}

/** Draws a signature on the proof-of-delivery pad (pointer events, like a finger on the phone). */
export async function sign(page: Page, pad: Locator) {
  const box = await pad.boundingBox();
  if (!box) throw new Error('signature pad not visible');
  const y = box.y + box.height / 2;
  await page.mouse.move(box.x + box.width * 0.15, y);
  await page.mouse.down();
  for (let i = 1; i <= 8; i++) await page.mouse.move(box.x + box.width * (0.15 + i * 0.08), y + (i % 2 ? -25 : 25), { steps: 3 });
  await page.mouse.up();
}

/** API reads for §12 figures the screens do not show (serials and lots left in stock). */
export async function serialsInStock(page: Page, sku: string) {
  const variant = await variantBySku(page.request, sku);
  return call<string[]>(page.request, 'GET', `/stock/serials?variantId=${variant.variantId}`);
}

export async function lotsInStock(page: Page, sku: string) {
  const variant = await variantBySku(page.request, sku);
  const levels = await call<{ lotNumber: string | null; onHand: number }[]>(page.request, 'GET', `/stock/levels/${variant.variantId}`);
  const byLot = new Map<string, number>();
  for (const l of levels.filter((x) => x.onHand > 0)) byLot.set(l.lotNumber ?? '', (byLot.get(l.lotNumber ?? '') ?? 0) + l.onHand);
  return Object.fromEntries(byLot);
}

/** Whole-cell money as the app prints it ("4 531,20 MAD"); a zero balance may come out as "-0,00". */
export function moneyRe(value: number) {
  // Amounts only hold digits, separators and a comma: no regex metacharacter to escape.
  const sign = value === 0 ? '[-−]?' : '';
  return new RegExp('^\\s*' + sign + amount(value) + '\\s*MAD\\s*$');
}

/** Closing balance of an account statement (Relevé de compte). */
export async function expectClosingBalance(page: Page, value: number) {
  const closing = row(page, m('partners.statement.closing').split(' {')[0]);
  await expect(closing.getByRole('cell').last()).toHaveText(moneyRe(value));
}

/** Opens a partner's statement from its list (Tiers › Clients / Fournisseurs › fiche › Relevé). */
export async function openStatement(page: Page, list: 'customers' | 'suppliers', name: string) {
  await openMenu(page, list);
  await main(page).getByRole('link', { name }).first().click();
  await main(page).getByRole('link', { name: exact(m('partners.statement.open')) }).click();
  await expect(main(page).getByRole('heading', { level: 1, name: exact(m('partners.statement.title')) })).toBeVisible();
}
