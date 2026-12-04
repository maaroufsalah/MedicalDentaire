import { expect, test, type APIRequestContext } from '@playwright/test';
import { call, defaultWarehouse, firstPartner, today } from '../helpers';
import { choose, exact, expectSaved, expectTitle, field, fill, formItem, guidePassword, m, main, openMenu, pickRemote, signIn, toggle } from './demo-helpers';

// Functional tour complements (2026-12-04): a product with a size × colour grid, a complete receipt of it, then the
// stock levels and movements (each movement names its user, date and origin document). Runs after 01–12.
test.describe.configure({ mode: 'serial' });

const SIZES = ['S', 'M'];
const COLOURS = ['Blanc', 'Bleu'];
const BASE_SKU = `BLS${Date.now().toString(36).toUpperCase().slice(-4)}`;
const NAME = `Blouse de soins ${BASE_SKU}`;

type Variant = { id: string; sku: string; attributes: Record<string, string> | null };
type Movement = { occurredAt: string; type: string; sku: string; quantity: number; sourceNumber: string | null; userName: string | null };

test('13 · Tour : produit à variantes taille × couleur, réception complète, niveaux et mouvements', async ({ page }) => {
  guidePassword();
  const screen = main(page);
  const api: APIRequestContext = page.request;
  let productId = '';
  let variants: Variant[] = [];

  await test.step('Administrateur : produit avec grille taille × couleur', async () => {
    await signIn(page, 'admin');
    await openMenu(page, 'products');
    await screen.getByRole('link', { name: exact(m('products.new')) }).click();
    await expectTitle(page, m('products.new'));
    await fill(screen, m('common.name'), NAME);
    await pickRemote(page, formItem(screen, m('products.category')).getByRole('combobox'), 'Consommables');
    await pickRemote(page, formItem(screen, m('products.unit')).getByRole('combobox'), 'Pièce');
    await choose(page, field(screen, m('products.vat')), 'TVA 20 %');
    // Clothing is not lot-tracked.
    await toggle(screen.getByRole('switch', { name: exact(m('products.trackLots')) }), false);
    await toggle(screen.getByRole('switch', { name: exact(m('products.trackExpiry')) }), false);
    await fill(screen, m('products.sku'), BASE_SKU);
    await formItem(screen, m('products.salePriceShort')).getByRole('textbox').fill('120');

    await screen.getByRole('button', { name: exact(m('products.grid.open')) }).click();
    const box = page.getByRole('dialog');
    await box.getByLabel(m('products.grid.attribute').replace('{n}', '1')).fill('Taille');
    await box.getByLabel(m('products.grid.values')).first().fill(SIZES.join(', '));
    await box.getByLabel(m('products.grid.attribute').replace('{n}', '2')).fill('Couleur');
    await box.getByLabel(m('products.grid.values')).nth(1).fill(COLOURS.join(', '));
    await box.getByRole('button', { name: exact(m('products.grid.generate')) }).click();

    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    await expectSaved(page);
    await expect(page).toHaveURL(/\/catalog\/products\/[0-9a-f-]{36}$/);
    productId = page.url().split('/').pop()!;

    // Saved and read back: 4 variants, each with its size and colour (they used to be wiped on save).
    const product = await call<{ variants: Variant[] }>(api, 'GET', `/catalog/products/${productId}`);
    variants = product.variants;
    expect(variants.map((v) => v.sku).sort()).toEqual(SIZES.flatMap((s) => COLOURS.map((c) => `${BASE_SKU}-${s}-${c.toUpperCase()}`)).sort());
    for (const v of variants) expect(Object.keys(v.attributes ?? {})).toEqual(['Taille', 'Couleur']);

    // Saving again from the screen keeps the attributes.
    await page.reload();
    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    await expectSaved(page);
    const again = await call<{ variants: Variant[] }>(api, 'GET', `/catalog/products/${productId}`);
    for (const v of again.variants) expect(v.attributes).not.toBeNull();
  });

  await test.step('Achat et réception complète des 4 variantes (10 de chaque)', async () => {
    const wh = await defaultWarehouse(api);
    const supplier = await firstPartner(api, 'suppliers', 'DentaPro');
    const order = await call<{ id: string; number: string }>(api, 'POST', '/purchasing/orders', {
      supplierId: supplier.id, warehouseId: wh.id, documentDate: today(), expectedDate: null, notes: 'Tour fonctionnel',
      lines: variants.map((v) => ({ id: null, variantId: v.id, quantity: 10, unitPriceHt: 80, discountPercent: 0 })),
    });
    await call(api, 'POST', `/purchasing/orders/${order.id}/status`, { status: 'Confirmed' });
    const receipt = await call<{ id: string; number: string }>(api, 'POST', '/purchasing/receipts', { purchaseOrderId: order.id, supplierId: null, warehouseId: null, supplierDeliveryRef: 'BL-TOUR' });
    for (const v of variants) await call(api, 'POST', `/purchasing/receipts/${receipt.id}/scan`, { variantId: v.id, quantity: 10 });
    await call(api, 'POST', `/purchasing/receipts/${receipt.id}/validate`);
    const validated = await call<{ status: string; received: number; expected: number }>(api, 'GET', `/purchasing/receipts/${receipt.id}`);
    expect(validated).toMatchObject({ status: 'Validated', received: 40, expected: 40 });
    const after = await call<{ status: string }>(api, 'GET', `/purchasing/orders/${order.id}`);
    expect(after.status).toBe('Received');

    // Stock levels: 10 of each combination, valued at the purchase cost.
    for (const v of variants) {
      const levels = await call<{ items: { sku: string; onHand: number; averageCost?: number }[] }>(api, 'GET', `/stock/levels?q=${v.sku}`);
      expect(levels.items.find((l) => l.sku === v.sku)?.onHand).toBe(10);
    }

    // Movements: one receipt entry per variant, each with its user, date and origin document.
    const moves = await call<{ items: Movement[] }>(api, 'GET', `/stock/movements?pageSize=50&q=${BASE_SKU}`);
    const mine = moves.items.filter((mv) => mv.sku.startsWith(BASE_SKU));
    expect(mine).toHaveLength(4);
    for (const mv of mine) {
      expect(mv.sourceNumber, `movement ${mv.sku} origin document`).toBe(receipt.number);
      expect(mv.userName, `movement ${mv.sku} user`).toBeTruthy();
      expect(mv.quantity).toBe(10);
      expect(new Date(mv.occurredAt).getTime()).toBeGreaterThan(Date.now() - 60 * 60_000);
    }

    // The same on screen: Stock › Mouvements lists the receipt number and who did it.
    await openMenu(page, 'movements');
    await expect(screen.getByText(receipt.number).first()).toBeVisible();
    await expect(screen.getByText(mine[0]!.userName!).first()).toBeVisible();
  });
});
