import { readFileSync } from 'node:fs';
import path from 'node:path';
import { expect, type APIRequestContext, type Page, type TestInfo } from '@playwright/test';

/** Journeys run against the dev stack with its demo data: they create their own documents and never rely on counts. */
export const PASSWORD = process.env.E2E_PASSWORD ?? 'Demo@2026!';

/** Administrator sign-in address (the recette uses its own: E2E_ADMIN_EMAIL). */
export const ADMIN_EMAIL = process.env.E2E_ADMIN_EMAIL ?? 'admin@demo.ma';

/** Shared environments give each account its own password: E2E_PASSWORD_ADMIN, E2E_PASSWORD_CAISSE... */
export const passwordFor = (email: string) => process.env[`E2E_PASSWORD_${email.split('@')[0].toUpperCase()}`] ?? PASSWORD;

export const localeOf = (info: TestInfo) => (info.project.name === 'ar' ? 'ar' : 'fr');

type Messages = Record<string, unknown>;
const cache: Record<string, Messages> = {};

/** UI labels straight from the message catalogues, so selectors follow the translations. */
export function messages(locale: string) {
  cache[locale] ??= JSON.parse(readFileSync(path.join(__dirname, '..', 'messages', `${locale}.json`), 'utf8')) as Messages;
  return (key: string) => {
    const value = key.split('.').reduce<unknown>((node, part) => (node as Messages | undefined)?.[part], cache[locale]);
    if (typeof value !== 'string') throw new Error(`Missing message ${locale}:${key}`);
    return value;
  };
}

/** Exact, whole-string match for role names (labels such as "Valider" also appear inside longer ones). */
export const exact = (label: string) => new RegExp(`^\\s*${label.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*$`);

/** Signs in through the API: the auth cookies land in the page's context, so the browser is signed in too. */
export const login = (page: Page, email = ADMIN_EMAIL) => apiLogin(page.request, email);

/** Signs a standalone request context in (e.g. the `request` fixture, for setup as another user than the page's). */
export async function apiLogin(api: APIRequestContext, email = ADMIN_EMAIL) {
  const response = await api.post('/api/auth/login', { data: { email, password: passwordFor(email) } });
  expect(response.ok(), await response.text()).toBeTruthy();
  return api;
}

export async function call<T>(api: APIRequestContext, method: 'GET' | 'POST' | 'PUT', url: string, data?: unknown): Promise<T> {
  const response = await api.fetch(`/api${url}`, { method, data });
  const body = await response.text();
  expect(response.ok(), `${method} ${url}: ${body}`).toBeTruthy();
  return (body ? JSON.parse(body) : undefined) as T;
}

export type Variant = { variantId: string; sku: string; name: string; barcode: string | null; trackLots: boolean; trackExpiry: boolean; trackSerials: boolean };
type Page_<T> = { items: T[] };
type Location = { id: string; code: string; kind: string; isDefault: boolean };
export type Warehouse = { id: string; code: string; name: string; isDefault: boolean; locations: Location[] };

export const today = () => new Date().toISOString().slice(0, 10);
const inDays = (days: number) => new Date(Date.now() + days * 86_400_000).toISOString().slice(0, 10);
export const unique = (prefix: string) => `${prefix}${Date.now().toString(36).toUpperCase()}${Math.floor(Math.random() * 1296).toString(36).toUpperCase()}`;

export const variantBySku = async (api: APIRequestContext, sku: string) =>
  (await call<Page_<Variant>>(api, 'GET', `/catalog/variants?q=${encodeURIComponent(sku)}`)).items.find((v) => v.sku === sku) ?? fail(`No variant ${sku}`);

export const variantByCode = (api: APIRequestContext, code: string) => call<Variant>(api, 'GET', `/catalog/lookup/${encodeURIComponent(code)}`);

export async function defaultWarehouse(api: APIRequestContext) {
  const all = await call<Warehouse[]>(api, 'GET', '/stock/warehouses');
  return all.find((w) => w.isDefault) ?? all[0]!;
}

export const warehouse = async (api: APIRequestContext, id: string) => (await call<Warehouse[]>(api, 'GET', '/stock/warehouses')).find((w) => w.id === id)!;

export const shelf = (w: Warehouse) => w.locations.find((l) => l.kind === 'Storage' && l.isDefault) ?? w.locations.find((l) => l.kind === 'Storage')!;

export async function firstPartner(api: APIRequestContext, kind: 'customers' | 'suppliers', q = '') {
  const page = await call<Page_<{ id: string; code: string; name: string }>>(api, 'GET', `/partners/${kind}?q=${encodeURIComponent(q)}&pageSize=5`);
  return page.items[0] ?? fail(`No ${kind} matching "${q}"`);
}

/** On-hand quantity of a variant in a warehouse, all locations and lots. */
export async function onHand(api: APIRequestContext, variantId: string, warehouseId: string) {
  const levels = await call<{ onHand: number }[]>(api, 'GET', `/stock/levels/${variantId}?warehouseId=${warehouseId}`);
  return levels.reduce((sum, l) => sum + l.onHand, 0);
}

/** Puts stock in through a validated adjustment (a fresh lot / serials when the product tracks them). */
export async function addStock(api: APIRequestContext, v: Variant, warehouseId: string, locationId: string, quantity: number, serials: string[] = []) {
  const draft = await call<{ id: string }>(api, 'POST', '/stock/adjustments', {
    warehouseId, date: today(), reason: 'E2E stock', status: 'Draft',
    lines: [{
      variantId: v.variantId, locationId, quantity, serials,
      lotNumber: v.trackLots || v.trackExpiry ? unique('E2E-') : null, expiryDate: v.trackExpiry ? inDays(400) : null,
    }],
  });
  await call(api, 'POST', `/stock/adjustments/${draft.id}/validate`);
}

/** GS1 human-readable form, as some scanners send it: GTIN-14, then the optional expiry, lot and serial. */
export function gs1({ ean, expiry, lot, serial }: { ean: string; expiry?: string; lot?: string; serial?: string }) {
  let code = `(01)${ean.padStart(14, '0')}`;
  if (expiry) code += `(17)${expiry.slice(2, 4)}${expiry.slice(5, 7)}${expiry.slice(8, 10)}`;
  if (lot) code += `(10)${lot}`;
  if (serial) code += `(21)${serial}`;
  return code;
}

/** Types a code in the page's scan field and presses Enter, like a scanner does. */
export async function scan(page: Page, placeholder: string, code: string) {
  const field = page.getByPlaceholder(placeholder);
  await field.fill(code);
  await field.press('Enter');
}

/** Accepts the confirmation dialog opened by an action button. */
export async function confirmDialog(page: Page, label: string) {
  const dialog = page.getByRole('alertdialog').or(page.getByRole('dialog'));
  await dialog.getByRole('button', { name: exact(label) }).click();
}

function fail(message: string): never {
  throw new Error(message);
}
