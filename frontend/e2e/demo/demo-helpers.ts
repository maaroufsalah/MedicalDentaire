import { mkdirSync } from 'node:fs';
import path from 'node:path';
import { expect, type Locator, type Page } from '@playwright/test';
import { exact, messages } from '../helpers';

export { confirmDialog, exact, gs1, scan } from '../helpers';

/**
 * Helpers for the recorded demo (playwright.demo.config.ts). Everything goes through the screens a user sees,
 * signed in as the account that does the job in real life, so the videos double as the user guide.
 * Labels come from the French catalogue: a renamed label fails here instead of silently drifting from the guide.
 */
export const m = messages('fr');

/** Accounts of the "Démo Guide" tenant: `<role>@md-guide.test`, one shared password. */
export type GuideAccount = 'admin' | 'magasin' | 'stock' | 'achats' | 'ventes' | 'caisse' | 'compta' | 'livreur';
export const GUIDE_DOMAIN = 'md-guide.test';

export function guidePassword() {
  const password = process.env.GUIDE_PASSWORD;
  if (!password) {
    throw new Error('GUIDE_PASSWORD is not set: export the "guide" password of the recette before running the demo (pnpm demo:record).');
  }
  return password;
}

export const account = (name: GuideAccount) => ({ email: `${name}@${GUIDE_DOMAIN}`, password: guidePassword() });

/** Signs in through the real login page, so each video opens on who is doing the work. */
export async function signIn(page: Page, name: GuideAccount) {
  const { email, password } = account(name);
  await page.goto('/fr/login');
  await page.getByLabel(m('auth.email')).fill(email);
  await page.getByLabel(m('auth.password')).fill(password);
  await page.getByRole('button', { name: exact(m('auth.submit')) }).click();
  // A wrong password stays on the login page with an inline error: surface it rather than a selector timeout.
  await expect(page.getByText(m('auth.invalid')), `sign-in refused for ${email}`).toHaveCount(0);
  await expect(page.getByRole('button', { name: exact(m('shell.account')) })).toBeVisible();
  await expect(page).not.toHaveURL(/\/login/);
}

/** Signs out through the user menu (same page: the module stays in one video). */
export async function signOut(page: Page) {
  await page.getByRole('button', { name: exact(m('shell.account')) }).click();
  await page.getByRole('menuitem', { name: exact(m('shell.logout')) }).click();
  await expect(page).toHaveURL(/\/login/);
}

export async function switchUser(page: Page, name: GuideAccount) {
  await signOut(page);
  await signIn(page, name);
}

/** Opens a screen from the side menu (`nav.<item>` key), as a user would. */
export async function openMenu(page: Page, item: string) {
  const link = page.locator('nav').getByRole('link', { name: exact(m(`nav.${item}`)) });
  const href = await link.getAttribute('href');
  // A click during hydration can be lost: retry until the URL is the menu entry's.
  await expect(async () => {
    await link.click();
    if (href) await expect.poll(() => new URL(page.url()).pathname, { timeout: 5_000 }).toBe(href);
  }).toPass({ timeout: 60_000 });
}

/** The screen's own content, away from the shell (side menu, header search). */
export const main = (page: Page) => page.getByRole('main');

export async function expectTitle(page: Page, title: string) {
  await expect(main(page).getByRole('heading', { level: 1, name: exact(title) })).toBeVisible();
}

const escape = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
/** Form labels carry an optional required star after the text. */
export const labelRe = (label: string) => new RegExp(`^\\s*${escape(label)}\\s*\\*?\\s*$`);

/** Field wired to its label (TextField, NumberField, SelectField, SwitchField). */
export const field = (scope: Page | Locator, label: string) => scope.getByLabel(labelRe(label));

/** The form item around a label, for controls the label is not wired to (remote pickers, inline price cells). */
export function formItem(scope: Page | Locator, label: string) {
  const page = 'page' in scope ? scope.page() : scope;
  return scope.locator('[data-slot="form-item"]').filter({ has: page.locator('label').filter({ hasText: labelRe(label) }) });
}

export async function fill(scope: Page | Locator, label: string, value: string | number) {
  await field(scope, label).fill(String(value));
}

/** Picks an option of a Radix select. */
export async function choose(page: Page, trigger: Locator, option: string) {
  await trigger.click();
  await page.getByRole('option', { name: exact(option) }).click();
}

/** Sets a switch to the wanted state (clicks only when it differs, so the video shows real changes). */
export async function toggle(control: Locator, on: boolean) {
  if ((await control.getAttribute('aria-checked')) !== String(on)) await control.click();
  await expect(control).toHaveAttribute('aria-checked', String(on));
}

/** Searchable picker backed by the API (RemoteSelect): opens it, types, picks the row containing `pick`. */
export async function pickRemote(page: Page, combobox: Locator, search: string, pick: string | RegExp = search) {
  await combobox.click();
  // The previous picker may still be closing (its popover lingers a moment): the one just opened is the last portal.
  const popover = page.locator('[data-slot="popover-content"]').last();
  await popover.getByPlaceholder(m('common.search')).fill(search);
  await popover.getByRole('option').filter({ hasText: pick }).first().click();
}

/** The open dialog (form dialogs, confirmations). */
// Open dialogs only: a closed popover (role « dialog », data-state « closed ») may linger in the DOM while it animates out.
export const dialog = (page: Page) => page.getByRole('dialog').and(page.locator('[data-state="open"]'));

/** Submits a form dialog and waits for it to close (a validation error keeps it open and fails here). */
export async function saveDialog(page: Page, label = m('common.save')) {
  const box = dialog(page);
  await box.getByRole('button', { name: exact(label) }).click();
  await expect(box).toBeHidden();
}

export async function expectSaved(page: Page) {
  // Exact match: other toasts (« Logo enregistré »…) contain the same word.
  await expect(page.getByText(m('common.saved'), { exact: true }).first()).toBeVisible();
}

/** Table row of the current screen containing a text. */
export const row = (page: Page, text: string | RegExp) => main(page).getByRole('row').filter({ hasText: text });

/** Amount as the app prints it (fr-FR, two decimals, Western digits). */
export const amount = (value: number) =>
  new Intl.NumberFormat('fr-FR', { minimumFractionDigits: 2, maximumFractionDigits: 2, numberingSystem: 'latn' }).format(value);

/** Types in the list search box and waits for the filtered page from the API. */
export async function searchList(page: Page, term: string) {
  const box = main(page).getByPlaceholder(m('common.search'));
  if ((await box.inputValue()) === term) return;
  // An empty search drops `q` from the request; a cached page may answer without the network, hence the soft timeout.
  const listed = page
    .waitForResponse((r) => r.url().includes('/api/') && new URL(r.url()).searchParams.get('q') === (term || null), { timeout: 10_000 })
    .catch(() => undefined);
  await box.fill(term);
  await listed;
  await expect(main(page).locator('[aria-busy="true"]')).toHaveCount(0);
}

/**
 * The demo assumes a freshly reset tenant: a record that already exists would make the video lie
 * (duplicate codes, wrong totals), so stop with an explicit message instead.
 */
export async function expectAbsent(page: Page, term: string, what: string) {
  await searchList(page, term);
  await expect(main(page).getByText(m('common.noData')), `${what} already exists: the "Démo Guide" tenant is not fresh, run reset-demo first.`).toBeVisible();
  await searchList(page, '');
}

/** Same check for screens without a search box: the text must not be on screen. */
export async function expectNotListed(scope: Locator, text: string | RegExp, what: string) {
  await expect(scope.filter({ hasText: text }), `${what} already exists: the "Démo Guide" tenant is not fresh, run reset-demo first.`).toHaveCount(0);
}

// Screenshots, only when recording (DEMO_VIDEO=1): _demos/<YYYY-MM-DD>/screens/<module>-<NN>-<name>.png at the
// repository root (gitignored). The default run is a plain acceptance check and writes nothing there.
const localDate = () => {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};
export const DEMOS_DIR = path.join(__dirname, '..', '..', '..', '_demos', localDate());
const counters = new Map<string, number>();

export async function shot(page: Page, module: string, name: string) {
  if (!process.env.DEMO_VIDEO) return;
  const n = (counters.get(module) ?? 0) + 1;
  counters.set(module, n);
  const dir = path.join(DEMOS_DIR, 'screens');
  mkdirSync(dir, { recursive: true });
  // Let toasts and transitions settle so the picture matches what the video shows.
  await page.waitForLoadState('networkidle', { timeout: 5_000 }).catch(() => undefined);
  await page.screenshot({ path: path.join(dir, `${module}-${String(n).padStart(2, '0')}-${name}.png`) });
}

/** Path of a demo asset (logo...). */
export const asset = (name: string) => path.join(__dirname, 'assets', name);
