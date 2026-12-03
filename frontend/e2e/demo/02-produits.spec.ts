import { expect, test, type Page } from '@playwright/test';
import {
  amount, choose, dialog, exact, expectAbsent, expectSaved, expectTitle, field, fill, formItem, guidePassword, m, main, openMenu, pickRemote,
  row, saveDialog, searchList, shot, signIn, toggle,
} from './demo-helpers';
import { PRODUCTS as CATALOG } from './scenario';

// SCENARIO.md §2 — the administrator creates the three products of the scenario and prints their labels.
const MODULE = '02-produits';
const PRODUCTS = Object.values(CATALOG);
test.describe.configure({ mode: 'serial' });

// A product needs a category and a unit; the reset tenant may have none (SCENARIO.md does not list them).
const CATEGORIES = ['Consommables', 'Anesthésie', 'Diagnostic'];
const UNITS = [{ code: 'BTE', name: 'Boîte' }, { code: 'PCE', name: 'Pièce' }];

/** Creates a category / unit unless the reference list already has it (reference data, not scenario data). */
async function ensureNamed(page: Page, name: string, code?: string) {
  await searchList(page, name);
  await expect(main(page).getByText(m('common.noData')).or(row(page, name)).first()).toBeVisible();
  const present = await row(page, name).count();
  if (present === 0) {
    await main(page).getByRole('button', { name: exact(m('common.add')) }).click();
    const box = dialog(page);
    if (code) await fill(box, m('common.code'), code);
    await fill(box, m('common.name'), name);
    await saveDialog(page);
    await expect(row(page, name)).toBeVisible();
  }
  await searchList(page, '');
}

test('02 · Produits : fiches, traçabilité, TVA, code-barres et étiquettes', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion administrateur', async () => {
    await signIn(page, 'admin');
  });

  await test.step('Catalogue › Catégories : catégories et unités', async () => {
    await openMenu(page, 'categories');
    await expectTitle(page, m('catalog.categoriesTitle'));
    for (const name of CATEGORIES) await ensureNamed(page, name);
    await shot(page, MODULE, 'categories');
    await screen.getByRole('tab', { name: exact(m('catalog.tabs.units')) }).click();
    for (const unit of UNITS) await ensureNamed(page, unit.name, unit.code);
    await shot(page, MODULE, 'unites');
  });

  for (const product of PRODUCTS) {
    await test.step(`Catalogue › Produits › Nouveau produit : ${product.sku}`, async () => {
      await openMenu(page, 'products');
      await expectTitle(page, m('products.title'));
      await expectAbsent(page, product.sku, `Product ${product.sku}`);
      await screen.getByRole('link', { name: exact(m('products.new')) }).click();
      await expectTitle(page, m('products.new'));

      await fill(screen, m('common.name'), product.name);
      await pickRemote(page, formItem(screen, m('products.category')).getByRole('combobox'), product.category);
      await pickRemote(page, formItem(screen, m('products.unit')).getByRole('combobox'), product.unit);
      await choose(page, field(screen, m('products.vat')), product.vat);

      // New products default to lot + expiry tracking; the thermometer is followed by serial number instead.
      const serial = product.tracking === 'serial';
      await toggle(screen.getByRole('switch', { name: exact(m('products.trackLots')) }), !serial);
      await toggle(screen.getByRole('switch', { name: exact(m('products.trackExpiry')) }), !serial);
      await toggle(screen.getByRole('switch', { name: exact(m('products.trackSerials')) }), serial);

      await fill(screen, m('products.sku'), product.sku);
      // The price cells' labels are not wired to their inputs: reach them through their form item.
      await formItem(screen, m('products.salePriceShort')).getByRole('textbox').fill(String(product.price));
      const barcode = screen.getByPlaceholder(m('products.addBarcode'));
      await barcode.fill(product.ean);
      await barcode.press('Enter');
      await expect(screen.getByText(product.ean, { exact: true })).toBeVisible();

      await screen.getByRole('button', { name: exact(m('common.save')) }).click();
      await expectSaved(page);
      await expect(page).toHaveURL(/\/catalog\/products\/[0-9a-f-]{36}$/);
      await expectTitle(page, product.name);
      await expect(screen.getByText(product.ean, { exact: true })).toBeVisible();
      await shot(page, MODULE, `fiche-${product.sku.toLowerCase()}`);
    });
  }

  await test.step('Catalogue › Produits : contrôle de la liste', async () => {
    await openMenu(page, 'products');
    for (const product of PRODUCTS) {
      const line = row(page, product.sku);
      await expect(line).toContainText(product.name);
      await expect(line).toContainText(amount(product.price));
      if (product.tracking === 'serial') await expect(line).toContainText(m('products.serials'));
      else await expect(line).toContainText(m('products.expiry'));
    }
    await shot(page, MODULE, 'liste-produits');
  });

  await test.step('Catalogue › Étiquettes : PDF des 3 produits', async () => {
    await openMenu(page, 'labels');
    await expectTitle(page, m('labels.title'));
    const picker = screen.getByRole('combobox').filter({ hasText: m('labels.addProduct') });
    for (const product of PRODUCTS) await pickRemote(page, picker, product.sku, product.sku);
    for (const product of PRODUCTS) await expect(screen.getByText(product.ean, { exact: true })).toBeVisible();
    await choose(page, screen.getByRole('combobox').filter({ hasText: m(`labels.formats.Thermal50x30`) }), m('labels.formats.A4Sheet24'));
    await shot(page, MODULE, 'etiquettes');

    // The PDF opens in a new tab: check the response, then close that tab so it does not end up in the video.
    const pdf = page.waitForResponse((r) => r.url().includes('/api/catalog/labels') && r.request().method() === 'POST');
    const popup = page.context().waitForEvent('page', { timeout: 15_000 }).catch(() => null);
    await screen.getByRole('button', { name: exact(m('labels.pdf')) }).click();
    const response = await pdf;
    expect(response.ok(), `labels PDF: HTTP ${response.status()}`).toBeTruthy();
    expect(response.headers()['content-type']).toContain('application/pdf');
    expect((await response.body()).subarray(0, 5).toString()).toBe('%PDF-');
    await (await popup)?.close();
  });
});
