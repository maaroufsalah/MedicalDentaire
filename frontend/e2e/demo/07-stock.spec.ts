import { expect, test, type Page } from '@playwright/test';
import { choose, confirmDialog, dialog, exact, expectTitle, gs1, guidePassword, m, main, openMenu, row, scan, shot, signIn } from './demo-helpers';
import { chooseLocation, expectLevel, expectStatus, expectStockValue, labelled, qty } from './helpers-purchasing';
import { PRODUCTS, RECEIPT_2, STOCK_OPS, SUPPLIER, VALUATION } from './scenario';

// SCENARIO.md §7 — the stock manager: levels, a transfer between two shelves, a breakage adjustment, a rotating count
// by scan, the expiry alerts and a lot recall (consultation only: the lot is never blocked here).
const MODULE = '07-stock';
test.describe.configure({ mode: 'serial' });

const { gants, articaine, thermometre } = PRODUCTS;
const WAREHOUSE = 'Dépôt Casablanca';
const start = VALUATION.afterInvoice;

async function openLevels(page: Page) {
  await openMenu(page, 'stockLevels');
  await expectTitle(page, m('stock.levelsTitle'));
  // REC-03 workaround: levels (and the per-lot detail) seen earlier in the session stay stale for up to 30 s after a
  // transfer, an adjustment or a count is validated; reload to read the server state.
  await page.reload();
}

/** Card of an operation line (transfer, adjustment), by SKU. */
const opCard = (page: Page, sku: string) => main(page).locator('[data-slot="card"]').filter({ hasText: sku });

/** « Valider » on a stock operation + « Valider et mouvementer le stock ? ». */
async function validateOperation(page: Page) {
  await main(page).getByRole('button', { name: exact(m('common.validate')) }).click();
  await confirmDialog(page, m('common.confirm'));
  await expectStatus(page, m('stock.statuses.Validated'));
}

test('07 · Stock : niveaux, transfert, ajustement, inventaire au scan, alertes DLC, rappel de lot', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion responsable stock', async () => {
    await signIn(page, 'stock');
  });

  await test.step('Stock › Niveaux de stock : physique / réservé / disponible', async () => {
    await openLevels(page);
    for (const [product, line] of [[gants, start.gants], [articaine, start.articaine], [thermometre, start.thermometre]] as const) {
      await expectLevel(page, product.sku, { onHand: line.qty, reserved: 0, available: line.qty, cump: line.cump, value: line.value });
    }
    await expectStockValue(page, start.total);
    await shot(page, MODULE, 'niveaux');
    // Detail per location and lot (FEFO order of the lots).
    await row(page, gants.sku).click();
    const sheet = dialog(page);
    for (const lot of ['GNT-2702', 'GNT-2709', 'GNT-2712']) await expect(sheet.getByRole('row').filter({ hasText: lot })).toContainText(STOCK_OPS.transfer.from);
    await shot(page, MODULE, 'niveaux-detail-gants');
    await page.keyboard.press('Escape');
    await expect(sheet).toBeHidden();
  });

  await test.step(`Stock › Transferts › Nouveau transfert : ${STOCK_OPS.transfer.quantity} gants lot ${STOCK_OPS.transfer.lot} ${STOCK_OPS.transfer.from} → ${STOCK_OPS.transfer.to}`, async () => {
    const op = STOCK_OPS.transfer;
    await openMenu(page, 'transfers');
    await expectTitle(page, m('stock.transfersTitle'));
    await screen.getByRole('link', { name: exact(m('stock.newTransfer')) }).click();
    await expectTitle(page, m('stock.newTransfer'));
    // Same warehouse on both sides: a move between two shelves. Pick « Vers » before the lines (it locks afterwards).
    await expect(labelled(screen, m('stock.fromWarehouse')).getByRole('combobox')).toContainText(WAREHOUSE);
    const to = labelled(screen, m('stock.toWarehouse')).getByRole('combobox');
    if (!(await to.innerText()).includes(WAREHOUSE)) await choose(page, to, WAREHOUSE);
    await scan(page, m('stock.scanToAdd'), gs1({ ean: op.product.ean, expiry: op.expiry, lot: op.lot }));
    const card = opCard(page, op.product.sku);
    await expect(labelled(card, m('stock.source')).getByRole('combobox')).toContainText(`${op.from} · ${op.lot}`);
    await chooseLocation(page, labelled(card, m('stock.destination')).getByRole('combobox'), op.to);
    await labelled(card, m('stock.quantity')).locator('input').fill(String(op.quantity));
    await shot(page, MODULE, 'transfert');
    await validateOperation(page);
    await expect(page).toHaveURL(/\/stock\/transfers\/[0-9a-f-]{36}$/);

    await openLevels(page);
    await row(page, gants.sku).click();
    const lines = dialog(page).getByRole('row').filter({ hasText: op.lot });
    await expect(lines.filter({ hasText: op.to })).toContainText(qty(op.quantity));
    await expect(lines.filter({ hasText: op.from })).toContainText(qty(RECEIPT_2.gants.received - op.quantity));
    await shot(page, MODULE, 'transfert-niveaux');
    await page.keyboard.press('Escape');
    // A move between shelves changes neither the quantity nor the value.
    await expectLevel(page, gants.sku, { onHand: start.gants.qty, value: start.gants.value });
  });

  await test.step(`Stock › Ajustements › Nouvel ajustement : −1 articaïne lot ${STOCK_OPS.adjustment.lot} (« ${STOCK_OPS.adjustment.reason} »)`, async () => {
    const op = STOCK_OPS.adjustment;
    await openMenu(page, 'adjustments');
    await expectTitle(page, m('stock.adjustmentsTitle'));
    await screen.getByRole('link', { name: exact(m('stock.newAdjustment')) }).click();
    await expectTitle(page, m('stock.newAdjustment'));
    await labelled(screen, m('stock.reason')).locator('input').fill(op.reason);
    await scan(page, m('stock.scanToAdd'), gs1({ ean: op.product.ean, expiry: op.expiry, lot: op.lot }));
    const card = opCard(page, op.product.sku);
    await expect(labelled(card, m('stock.lot')).locator('input')).toHaveValue(op.lot);
    await expect(labelled(card, m('stock.location')).getByRole('combobox')).toContainText(STOCK_OPS.transfer.from);
    // « Sortie » turns the line into a negative quantity (1 box out).
    await card.getByRole('button', { name: exact(m('stock.remove')) }).click();
    await expect(labelled(card, m('stock.quantity')).locator('input')).toHaveValue(String(Math.abs(op.quantity)));
    await shot(page, MODULE, 'ajustement-casse');
    await validateOperation(page);

    // 20 → 19 boxes; the CUMP stays at 180,00 and the stock value drops by 180,00 (the loss at CUMP).
    await openLevels(page);
    await expectLevel(page, articaine.sku, { onHand: 19, available: 19, cump: start.articaine.cump, value: start.articaine.value - start.articaine.cump });
    await expectStockValue(page, start.total - start.articaine.cump);
    await shot(page, MODULE, 'ajustement-niveaux');
  });

  await test.step(`Stock › Inventaires › Nouvel inventaire (tournant) : lot ${STOCK_OPS.count.lot} compté ${STOCK_OPS.count.counted}`, async () => {
    const op = STOCK_OPS.count;
    await openMenu(page, 'inventory');
    await expectTitle(page, m('stock.inventoryTitle'));
    await screen.getByRole('button', { name: exact(m('stock.newCount')) }).click();
    const box = dialog(page);
    // Rotating count: only what is counted is corrected (a full count would zero everything not scanned).
    await expect(labelled(box, m('stock.scope')).getByRole('combobox')).toHaveText(m('stock.scopes.Partial'));
    await labelled(box, m('common.notes')).locator('input').fill('Comptage tournant gants');
    await box.getByRole('button', { name: exact(m('stock.startCount')) }).click();
    await expect(page).toHaveURL(/\/stock\/inventory\/[0-9a-f-]{36}$/);

    // Scan the shelf label, type the counted quantity, then scan the GS1 code of the lot.
    await scan(page, m('stock.scanCount'), op.location);
    await expect(labelled(screen, m('stock.currentLocation')).getByRole('combobox')).toContainText(op.location);
    await labelled(screen, m('stock.quantity')).locator('input').fill(String(op.counted));
    const counted = page.waitForResponse((r) => /\/stock\/counts\/[^/]+\/lines$/.test(r.url()) && r.request().method() === 'POST');
    await scan(page, m('stock.scanCount'), gs1({ ean: op.product.ean, expiry: op.expiry, lot: op.lot }));
    expect((await counted).ok()).toBeTruthy();

    const line = row(page, op.lot);
    const cells = line.getByRole('cell');
    await expect(cells.nth(0)).toHaveText(op.location);
    await expect(cells.nth(3)).toHaveText(qty(op.expected));
    await expect(cells.nth(4).locator('input')).toHaveValue(String(op.counted));
    await expect(cells.nth(5)).toHaveText(qty(op.counted - op.expected));
    await expect(screen.getByText(m('stock.gaps').replace('{count}', '1'))).toBeVisible();
    await shot(page, MODULE, 'inventaire-ecart');

    await screen.getByRole('button', { name: exact(m('common.validate')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await expectStatus(page, m('stock.countStatuses.Validated'));

    await openLevels(page);
    await expectLevel(page, gants.sku, { onHand: start.gants.qty - 1, available: start.gants.qty - 1, cump: start.gants.cump, value: start.gants.value - start.gants.cump });
    await shot(page, MODULE, 'inventaire-niveaux');
  });

  await test.step(`Stock › Alertes : le lot ${STOCK_OPS.expiringLot} (DLC 28/02/2027) dans les péremptions à venir`, async () => {
    await openMenu(page, 'alerts');
    await expectTitle(page, m('stock.alertsTitle'));
    const expiring = screen.locator('[data-slot="card"]').filter({ hasText: m('stock.expiringTitle') });
    const lot = expiring.getByRole('row').filter({ hasText: STOCK_OPS.expiringLot });
    await expect(lot).toContainText(gants.sku);
    // 30 received − 1 found missing at the count.
    await expect(lot.getByRole('cell').last()).toHaveText(qty(STOCK_OPS.count.counted));
    await shot(page, MODULE, 'alertes-dlc');
  });

  await test.step(`Stock › Rappel de lot : ${STOCK_OPS.recallLot} (consultation seulement)`, async () => {
    await openMenu(page, 'recall');
    await expectTitle(page, m('stock.recallTitle'));
    await scan(page, m('stock.recallPlaceholder'), STOCK_OPS.recallLot);
    const card = screen.locator('[data-slot="card"]').filter({ hasText: articaine.name });
    await expect(card).toContainText(`${m('stock.lot')} ${STOCK_OPS.recallLot}`);
    await expect(card).toContainText(m('stock.lotStatuses.Active'));
    // Where it came from: both receipts of DentaPro (18 then 2); where it is: 19 boxes on A-01; no customer yet.
    const receipts = card.getByText(m('stock.recallReceipts'), { exact: true }).locator('xpath=..').getByRole('row');
    await expect(receipts.filter({ hasText: SUPPLIER.name })).toHaveCount(2);
    await expect(receipts.filter({ hasText: SUPPLIER.name }).getByRole('cell').filter({ hasText: /^\s*18\s*$/ })).toHaveCount(1);
    const remaining = card.getByText(m('stock.recallRemaining'), { exact: true }).locator('xpath=..');
    await expect(remaining.getByRole('row').filter({ hasText: STOCK_OPS.transfer.from })).toContainText(qty(19));
    // Consultation only: « Bloquer le lot » is shown, never clicked in the guide.
    await expect(card.getByRole('button', { name: exact(m('stock.block')) })).toBeVisible();
    await shot(page, MODULE, 'rappel-de-lot');
  });
});
