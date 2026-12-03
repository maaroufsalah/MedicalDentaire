import { expect, test } from '@playwright/test';
import { amount, confirmDialog, exact, expectNotListed, expectTitle, guidePassword, m, main, openMenu, pickRemote, row, shot, signIn } from './demo-helpers';
import { expectPdf, expectStatus, expectTotals, labelled, lineRows, qty, scanToAdd, setLine } from './helpers-purchasing';
import { PURCHASE_ORDER, SUPPLIER } from './scenario';

// SCENARIO.md §5 — the buyer orders the three products from DentaPro (CF-1) and confirms the order.
const MODULE = '05-achats';
test.describe.configure({ mode: 'serial' });

test('05 · Achats : commande fournisseur CF-1 à DentaPro, confirmée', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion acheteur', async () => {
    await signIn(page, 'achats');
  });

  await test.step('Achats › Commandes fournisseur : aucune commande DentaPro', async () => {
    await openMenu(page, 'purchaseOrders');
    await expectTitle(page, m('purchasing.orders.title'));
    await expect(screen.locator('[aria-busy="true"]')).toHaveCount(0);
    await expectNotListed(screen.getByRole('row'), SUPPLIER.name, 'Purchase order to DentaPro');
  });

  await test.step('Nouvelle commande : fournisseur et entrepôt', async () => {
    await screen.getByRole('link', { name: exact(m('purchasing.orders.new')) }).click();
    await expectTitle(page, m('purchasing.orders.new'));
    await pickRemote(page, labelled(screen, m('purchasing.supplier')).getByRole('combobox'), 'DentaPro', SUPPLIER.name);
    await expect(labelled(screen, m('purchasing.supplier')).getByRole('combobox')).toContainText(SUPPLIER.name);
    // The order goes to the default warehouse, proposed by the screen.
    await expect(labelled(screen, m('purchasing.warehouse')).getByRole('combobox')).toContainText('Dépôt Casablanca');
  });

  await test.step('Lignes : scan des produits, quantités et prix d\'achat HT', async () => {
    for (const line of PURCHASE_ORDER.lines) {
      await scanToAdd(page, line.product.ean, line.product.sku);
      const editable = lineRows(page, line.product.sku);
      await setLine(editable, { quantity: line.quantity, price: line.price });
      await expect(editable).toContainText(amount(line.ht));
    }
    await expectTotals(page, PURCHASE_ORDER.totalHt, PURCHASE_ORDER.totalTax, PURCHASE_ORDER.totalTtc);
    await shot(page, MODULE, 'commande-lignes');
  });

  await test.step('Enregistrer puis Confirmer la commande', async () => {
    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    await expect(page).toHaveURL(/\/purchasing\/orders\/[0-9a-f-]{36}$/);
    await expectStatus(page, m('documents.statuses.Draft'));
    await screen.getByRole('button', { name: exact(m('purchasing.orders.confirm')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await expectStatus(page, m('documents.statuses.Confirmed'));
    // Locked once confirmed: the lines become read-only and gain the « Reçu » column (nothing received yet).
    for (const line of PURCHASE_ORDER.lines) {
      const cells = lineRows(page, line.product.sku).getByRole('cell');
      await expect(cells.nth(1)).toHaveText(qty(line.quantity));
      await expect(cells.nth(2)).toHaveText(qty(0));
      await expect(cells.nth(3)).toHaveText(amount(line.price));
    }
    await expectTotals(page, PURCHASE_ORDER.totalHt, PURCHASE_ORDER.totalTax, PURCHASE_ORDER.totalTtc);
    await shot(page, MODULE, 'commande-confirmee');
  });

  await test.step('Imprimer le bon de commande (PDF)', async () => {
    await expectPdf(page, (url) => /\/api\/documents\/purchase-order\/[0-9a-f-]{36}\/pdf/.test(url),
      () => screen.getByRole('button', { name: exact(m('common.print')) }).click());
  });

  await test.step('Achats › Commandes fournisseur : CF-1 confirmée', async () => {
    await openMenu(page, 'purchaseOrders');
    const order = row(page, SUPPLIER.name);
    await expect(order).toHaveCount(1);
    await expect(order).toContainText(m('documents.statuses.Confirmed'));
    await expect(order).toContainText(amount(PURCHASE_ORDER.totalTtc));
    await shot(page, MODULE, 'liste-commandes');
  });
});
