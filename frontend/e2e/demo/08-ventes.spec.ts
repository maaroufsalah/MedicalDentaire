import { expect, test, type Page } from '@playwright/test';
import { amount, dialog, exact, expectTitle, guidePassword, m, main, openMenu, row, shot, signIn, switchUser, toggle } from './demo-helpers';
import {
  act, addLine, expectLevel, expectLot, expectStatus, expectTotals, isoInDays, pickCustomer, scanPick, scanPicks, toDeliverOfLot, validateDelivery,
} from './helpers-sales';
import { BENALI, CREDIT_1, OVER_LIMIT, PRODUCTS, SALE_1, SALE_3, type SaleLine } from './scenario';

// SCENARIO.md §8 — the sales rep quotes, orders, delivers by scan (FEFO) and invoices Cabinet Dr Benali; the accountant issues
// the credit note; the credit limit then refuses an order and a smaller one goes through.
const MODULE = '08-ventes';
test.describe.configure({ mode: 'serial' });

const { gants, articaine, thermometre } = PRODUCTS;
const credit = (page: Page) => main(page).getByTestId('customer-credit');

/** New order for Benali from Ventes › Commandes client, saved as a draft. */
async function draftOrder(page: Page, lines: readonly SaleLine[], totals: { ht: number; tax: number; ttc: number }) {
  await openMenu(page, 'salesOrders');
  await expectTitle(page, m('sales.orders.title'));
  await main(page).getByRole('link', { name: exact(m('sales.orders.new')) }).click();
  await pickCustomer(page, BENALI.name);
  for (const line of lines) await addLine(page, line);
  await expectTotals(page, totals);
  await act(page, m('common.save'), null);
  await expect(page).toHaveURL(/\/sales\/orders\/[0-9a-f-]{36}$/);
  await expectStatus(page, m('documents.statuses.Draft'));
}

/** Issues the draft invoice the delivery note opened, and checks its totals. */
async function issueInvoice(page: Page, totals: { ht: number; tax: number; ttc: number }) {
  await act(page, m('sales.deliveries.invoice'), null);
  await expect(page).toHaveURL(/\/sales\/invoices\/[0-9a-f-]{36}$/);
  await expectTitle(page, m('sales.invoices.draftTitle'));
  await expectTotals(page, totals);
  await act(page, m('sales.invoices.issue'));
  await expectStatus(page, m('documents.statuses.Issued'));
}

test('08 · Ventes : devis, commande, livraison FEFO, facture, avoir et plafond de crédit', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion commercial', async () => {
    await signIn(page, 'ventes');
  });

  await test.step('Ventes › Devis › Nouveau devis : DV-1 Cabinet Dr Benali (palier gants dès 10)', async () => {
    await openMenu(page, 'quotes');
    await expectTitle(page, m('sales.quotes.title'));
    await screen.getByRole('link', { name: exact(m('sales.quotes.new')) }).click();
    await expectTitle(page, m('sales.quotes.new'));
    await pickCustomer(page, BENALI.name);
    for (const line of SALE_1.lines) await addLine(page, line);
    await expectTotals(page, SALE_1);
    await act(page, m('common.save'), null);
    await expect(page).toHaveURL(/\/sales\/quotes\/[0-9a-f-]{36}$/);
    await shot(page, MODULE, 'devis-dv1');

    await act(page, m('sales.quotes.markSent'));
    await expectStatus(page, m('documents.statuses.Sent'));
    await act(page, m('sales.quotes.accept'));
    await expectStatus(page, m('documents.statuses.Accepted'));
  });

  await test.step('Devis › Transformer en commande › Confirmer : CC-1 réserve le stock', async () => {
    await act(page, m('sales.quotes.convert'), null);
    await dialog(page).getByRole('button', { name: exact(m('sales.quotes.convert')) }).click();
    await expect(page).toHaveURL(/\/sales\/orders\/[0-9a-f-]{36}$/);
    await expectStatus(page, m('documents.statuses.Draft'));
    await expectTotals(page, SALE_1);
    await act(page, m('sales.orders.confirm'));
    await expectStatus(page, m('documents.statuses.Confirmed'));
    await expect(credit(page)).toContainText(amount(SALE_1.ttc));
    await shot(page, MODULE, 'commande-cc1-confirmee');
  });

  await test.step('Stock › Niveaux de stock : physique / réservé / disponible', async () => {
    await openMenu(page, 'stockLevels');
    await expectTitle(page, m('stock.levelsTitle'));
    await expectLevel(page, gants.sku, ...SALE_1.reserved.gants);
    await expectLevel(page, articaine.sku, ...SALE_1.reserved.articaine);
    await expectLevel(page, thermometre.sku, ...SALE_1.reserved.thermometre);
    await shot(page, MODULE, 'reservations');
  });

  await test.step('Commande CC-1 › Préparer la livraison : BL-1 au scan, lots FEFO', async () => {
    await openMenu(page, 'salesOrders');
    await row(page, BENALI.name).filter({ hasText: m('documents.statuses.Confirmed') }).first().click();
    await act(page, m('sales.orders.deliver'), null);
    await expect(page).toHaveURL(/\/sales\/deliveries\/[0-9a-f-]{36}$/);

    // The proposal already follows FEFO: the gloves come from GNT-2702 (DLC 2027-02-28), the closest expiry.
    expect(await toDeliverOfLot(page, SALE_1.picks.gants.lot)).toBe(20);
    expect(await toDeliverOfLot(page, SALE_1.picks.articaine.lot)).toBe(5);
    await shot(page, MODULE, 'bl1-proposition-fefo');

    await scanPicks(page, { ean: gants.ean, ...SALE_1.picks.gants }, 20);
    await scanPicks(page, { ean: articaine.ean, ...SALE_1.picks.articaine }, 5);
    await scanPick(page, { ean: thermometre.ean, serial: SALE_1.picks.serial });
    await expect(screen).toContainText('26 / 26');
    await expect(row(page, thermometre.sku)).toContainText(SALE_1.picks.serial);
    await validateDelivery(page);
    await shot(page, MODULE, 'bl1-valide');
  });

  await test.step('BL-1 › Facturer › Émettre : FA-1, échéance à 30 jours', async () => {
    await issueInvoice(page, SALE_1);
    await expect(page.locator('#doc-second-date')).toHaveValue(isoInDays(SALE_1.dueInDays));
    await expect(screen).toContainText(`${m('documents.balance')}: ${amount(SALE_1.ttc)}`);
    await shot(page, MODULE, 'facture-fa1');
  });

  await test.step('Stock : sorties FEFO (GNT-2702 29 → 9, ART-2706 19 → 14)', async () => {
    await openMenu(page, 'stockLevels');
    await expectTitle(page, m('stock.levelsTitle'));
    // REC-03 workaround: the levels seen before the delivery note stay stale for up to 30 s after it is validated.
    await page.reload();
    await expectLevel(page, gants.sku, 79, 0, 79);
    const sheet = await expectLot(page, gants.sku, SALE_1.picks.gants.lot, SALE_1.lotsAfter.gants);
    await shot(page, MODULE, 'lots-apres-bl1');
    await page.keyboard.press('Escape');
    await expect(sheet).toBeHidden();
    await expectLevel(page, articaine.sku, 14, 0, 14);
    await expectLot(page, articaine.sku, SALE_1.picks.articaine.lot, SALE_1.lotsAfter.articaine);
    await page.keyboard.press('Escape');
  });

  await test.step('FA-1 › Créer un avoir : AV-1, 2 gants sans retour en stock (brouillon)', async () => {
    await openMenu(page, 'invoices');
    await row(page, BENALI.name).filter({ hasText: m('documents.statuses.Issued') }).first().click();
    await act(page, m('sales.invoices.creditNote'), null);
    const box = dialog(page);
    await box.getByRole('row').filter({ hasText: CREDIT_1.product.sku }).getByRole('textbox').fill(String(CREDIT_1.qty));
    await box.getByLabel(m('sales.creditNotes.reason')).fill(CREDIT_1.reason);
    // A commercial gesture: the goods stay with the customer.
    await toggle(box.getByRole('switch'), false);
    await box.getByRole('button', { name: exact(m('common.create')) }).click();
    await expect(page).toHaveURL(/\/sales\/credit-notes\/[0-9a-f-]{36}$/);
    await expectStatus(page, m('documents.statuses.Draft'));
    await expectTotals(page, CREDIT_1);
    await expect(screen.getByText(m('sales.creditNotes.awaitingValidation'))).toBeVisible();
    await shot(page, MODULE, 'avoir-brouillon');
  });

  await test.step('Comptable : Ventes › Avoirs › Émettre l\'avoir — encours Benali 3 119,00', async () => {
    await switchUser(page, 'compta');
    await openMenu(page, 'creditNotes');
    await expectTitle(page, m('sales.creditNotes.title'));
    await row(page, BENALI.name).filter({ hasText: m('documents.statuses.Draft') }).first().click();
    await act(page, m('sales.creditNotes.issue'));
    await expectStatus(page, m('documents.statuses.Issued'));
    await shot(page, MODULE, 'avoir-emis');

    await screen.locator('a[href*="/sales/invoices/"]').first().click();
    await expect(page).toHaveURL(/\/sales\/invoices\/[0-9a-f-]{36}$/);
    await expect(screen).toContainText(`${m('sales.credited')}: ${amount(CREDIT_1.ttc)}`);
    await expect(screen).toContainText(`${m('documents.balance')}: ${amount(CREDIT_1.outstandingAfter)}`);
    await expect(credit(page)).toContainText(amount(CREDIT_1.outstandingAfter));
    await shot(page, MODULE, 'fa1-apres-avoir');
  });

  await test.step('Commercial : nouvelle commande Benali refusée (plafond de crédit dépassé), puis annulée', async () => {
    await switchUser(page, 'ventes');
    await draftOrder(page, OVER_LIMIT.lines, OVER_LIMIT);
    await expect(credit(page)).toContainText(amount(OVER_LIMIT.outstanding));

    await act(page, m('sales.orders.confirm'));
    const refusal = dialog(page).filter({ hasText: m('creditLimit.exceededTitle') });
    await expect(refusal).toBeVisible();
    await expect(refusal).toContainText(m('creditLimit.exceededHint'));
    for (const value of [OVER_LIMIT.outstanding, OVER_LIMIT.ttc, OVER_LIMIT.total, OVER_LIMIT.limit]) await expect(refusal).toContainText(amount(value));
    // The sales rep cannot override: the dialog sends him to a manager instead of offering a reason field.
    await expect(refusal).toContainText(m('creditLimit.askManager'));
    await shot(page, MODULE, 'plafond-depasse');
    await refusal.getByRole('button', { name: exact(m('common.cancel')) }).click();
    await expect(refusal).toBeHidden();
    await expectStatus(page, m('documents.statuses.Draft'));

    await act(page, m('sales.orders.cancel'));
    await expectStatus(page, m('documents.statuses.Cancelled'));
  });

  await test.step('Commande CC-3 dans le plafond › BL (TH-0003) › FA-2 — encours 4 215,40', async () => {
    await draftOrder(page, SALE_3.lines, SALE_3);
    await act(page, m('sales.orders.confirm'));
    await expectStatus(page, m('documents.statuses.Confirmed'));
    await act(page, m('sales.orders.deliver'), null);
    await expect(page).toHaveURL(/\/sales\/deliveries\/[0-9a-f-]{36}$/);
    await scanPick(page, { ean: thermometre.ean, serial: SALE_3.serial });
    await scanPicks(page, { ean: articaine.ean, ...SALE_1.picks.articaine }, 2);
    await expect(screen).toContainText('3 / 3');
    await validateDelivery(page);
    await issueInvoice(page, SALE_3);
    await expect(credit(page)).toContainText(amount(SALE_3.outstandingAfter));
    await shot(page, MODULE, 'facture-fa2');
  });
});
