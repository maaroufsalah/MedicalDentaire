import { expect, test, type Page } from '@playwright/test';
import { call } from '../helpers';
import {
  amount, confirmDialog, dialog, exact, expectTitle, gs1, guidePassword, m, main, openMenu, pickRemote, row, shot, signIn, switchUser,
} from './demo-helpers';
import {
  blurSave, cardFigure, chooseLocation, expectLevel, expectPdf, expectStatus, expectStockValue, expectTotals, labelled, lineRows, money,
  openFromList, qty, receiptCard, receiptScan, receivedInput, scanToAdd, setDiscrepancy, setLine,
} from './helpers-purchasing';
import { PRODUCTS, PURCHASE_ORDER, PUT_AWAY, RECEIPT_1, RECEIPT_2, SUPPLIER, SUPPLIER_CREDIT, SUPPLIER_INVOICE, VALUATION } from './scenario';

// SCENARIO.md §6 — the centrepiece: partial receipt by scan with lots, expiry dates, serials and discrepancies, the
// remainder received later, then the supplier invoice at another price (CUMP revalued) and a discount credit note.
// The storekeeper receives; the accountant (who sees the valuation) checks the CUMP after each step and books the invoice.
const MODULE = '06-reception';
test.describe.configure({ mode: 'serial' });

const { gants, articaine, thermometre } = PRODUCTS;
const [lotA, lotB] = RECEIPT_1.gants;

type Valuation = (typeof VALUATION)[keyof typeof VALUATION];

/** Stock › Niveaux de stock: quantity, CUMP and value of the three products, and the total stock value. */
async function checkValuation(page: Page, v: Valuation, name: string) {
  await openMenu(page, 'stockLevels');
  await expectTitle(page, m('stock.levelsTitle'));
  // REC-03 workaround: levels and valuation shown earlier in the session are not refreshed after a receipt or a
  // supplier invoice is validated (up to 30 s stale).
  await page.reload();
  for (const [product, line] of [[gants, v.gants], [articaine, v.articaine], [thermometre, v.thermometre]] as const) {
    await expectLevel(page, product.sku, { onHand: line.qty, reserved: 0, available: line.qty, cump: line.cump, value: line.value });
  }
  await expectStockValue(page, v.total);
  await shot(page, MODULE, name);
}

/** Achats › Commandes fournisseur → CF-1 (the only DentaPro order of the fresh tenant). */
async function openOrder(page: Page) {
  await openMenu(page, 'purchaseOrders');
  await expectTitle(page, m('purchasing.orders.title'));
  await openFromList(page, SUPPLIER.name);
  await expect(page).toHaveURL(/\/purchasing\/orders\/[0-9a-f-]{36}$/);
  // REC-03 workaround: validating a receipt does not refresh the order already shown in this session (status and
  // received quantities stay stale for up to 30 s); reload to read the server state.
  await page.reload();
}

/** « Réceptionner » on the order: opens a draft receipt expecting what is still due. */
async function receive(page: Page) {
  await main(page).getByRole('button', { name: exact(m('purchasing.orders.receive')) }).click();
  await expect(page).toHaveURL(/\/purchasing\/receipts\/[0-9a-f-]{36}$/);
  await expectStatus(page, m('documents.statuses.Draft'));
  return (await main(page).getByRole('heading', { level: 1 }).innerText()).trim();
}

/** Put-away location for everything scanned next (the dock is only the proposal). */
async function putAwayOn(page: Page, code: string) {
  await chooseLocation(page, labelled(main(page), m('purchasing.receipts.putAway')).getByRole('combobox'), code);
}

/** « Progression (reçu / attendu) » caption and its figures. */
const progress = (page: Page) => main(page).getByText(m('purchasing.receipts.progress'), { exact: true }).locator('xpath=..');

/** « Valider » + confirmation; the receipt then proposes its labels. */
async function validateReceipt(page: Page) {
  await main(page).getByRole('button', { name: exact(m('common.validate')) }).click();
  await confirmDialog(page, m('common.confirm'));
  await expect(page.getByText(m('purchasing.receipts.validated')).first()).toBeVisible();
  await expect(dialog(page).getByRole('heading', { name: exact(m('purchasing.receipts.labelsTitle')) })).toBeVisible();
}

test('06 · Réception : R1 partielle au scan, reliquat R2, facture FF-1 avec écart de prix, avoir AF-1', async ({ page }) => {
  guidePassword();
  const screen = main(page);
  let r1 = '';

  await test.step('Connexion magasinier', async () => {
    await signIn(page, 'magasin');
  });

  await test.step('Achats › Commandes fournisseur › CF-1 → Réceptionner', async () => {
    await openOrder(page);
    await expectStatus(page, m('documents.statuses.Confirmed'));
    r1 = await receive(page);
    // Expected = the whole order; the dock (QUAI) is proposed as put-away location.
    for (const line of PURCHASE_ORDER.lines) {
      await expect(cardFigure(receiptCard(page, line.product.sku), m('purchasing.receipts.expected'))).toContainText(qty(line.quantity));
    }
    await shot(page, MODULE, 'r1-attendu');
  });

  await test.step(`R1 · emplacement de rangement ${PUT_AWAY}`, async () => {
    await putAwayOn(page, PUT_AWAY);
  });

  await test.step(`R1 · gants : lot ${lotA.lot} (${lotA.received}) et lot ${lotB.lot} (${lotB.received}, dont ${lotB.rejected} endommagés)`, async () => {
    // One GS1 scan per carton brings product, lot and expiry date; the counted quantity is then typed.
    await receiptScan(page, gs1({ ean: gants.ean, expiry: lotA.expiry, lot: lotA.lot }));
    const first = receiptCard(page, gants.sku, lotA.lot);
    await expect(labelled(first, m('stock.expiry')).locator('input')).toHaveValue(lotA.expiry);
    await blurSave(page, receivedInput(first), lotA.received);

    // Second lot of the same order line: the receipt opens a separate line for it.
    await receiptScan(page, gs1({ ean: gants.ean, expiry: lotB.expiry, lot: lotB.lot }));
    const second = receiptCard(page, gants.sku, lotB.lot);
    await expect(labelled(second, m('stock.expiry')).locator('input')).toHaveValue(lotB.expiry);
    await blurSave(page, receivedInput(second), lotB.received);
    // Refused units switch the line to « Endommagé », which needs a reason.
    await blurSave(page, labelled(second, m('purchasing.receipts.rejected')).locator('input'), lotB.rejected);
    await expect(labelled(second, m('purchasing.receipts.discrepancy')).getByRole('combobox')).toHaveText(m('purchasing.discrepancies.Damaged'));
    await blurSave(page, labelled(second, m('purchasing.receipts.reason')).locator('input'), lotB.reason!);
    await shot(page, MODULE, 'r1-gants-deux-lots-endommage');
  });

  await test.step(`R1 · articaïne : ${RECEIPT_1.articaine.received} reçues, écart « Manquant »`, async () => {
    const lot = RECEIPT_1.articaine;
    await receiptScan(page, gs1({ ean: articaine.ean, expiry: lot.expiry, lot: lot.lot }));
    const card = receiptCard(page, articaine.sku, lot.lot);
    await blurSave(page, receivedInput(card), lot.received);
    await setDiscrepancy(page, card, 'Missing');
    await blurSave(page, labelled(card, m('purchasing.receipts.reason')).locator('input'), lot.reason);
    await shot(page, MODULE, 'r1-articaine-manquant');
  });

  await test.step('R1 · thermomètres : 3 numéros de série scannés', async () => {
    for (const serial of RECEIPT_1.serials) await receiptScan(page, gs1({ ean: thermometre.ean, serial }));
    const card = receiptCard(page, thermometre.sku);
    // Each serial is a chip with its own « Retirer » button, so its text is not the serial alone.
    for (const serial of RECEIPT_1.serials) await expect(card).toContainText(serial);
    await expect(card).toContainText(`${m('stock.serials')} (3/3)`);
    await expect(receivedInput(card)).toHaveValue('3');
  });

  await test.step('R1 · contrôle avant validation : emplacements et progression', async () => {
    for (const card of [receiptCard(page, gants.sku, lotA.lot), receiptCard(page, gants.sku, lotB.lot), receiptCard(page, articaine.sku), receiptCard(page, thermometre.sku)]) {
      await expect(labelled(card, m('stock.location')).getByRole('combobox')).toContainText(PUT_AWAY);
    }
    // Received (rejected units included) / expected: 30 + 32 + 18 + 3 = 83 of 125.
    await expect(progress(page)).toContainText(`${qty(83)} / ${qty(125)}`);
    await shot(page, MODULE, 'r1-avant-validation');
  });

  await test.step('R1 · Valider la réception, imprimer les étiquettes', async () => {
    await validateReceipt(page);
    const accepted = RECEIPT_1.accepted;
    await expect(dialog(page)).toContainText(String(accepted.gants + accepted.articaine + accepted.thermometre));
    await shot(page, MODULE, 'r1-validee-etiquettes');
    await dialog(page).getByRole('button', { name: exact(m('purchasing.receipts.printNow')) }).click();

    // The labels screen opens prefilled with the accepted lines, lots and expiry dates.
    await expect(page).toHaveURL(/\/catalog\/labels\?items=/);
    await expectTitle(page, m('labels.title'));
    const lots = screen.getByPlaceholder(m('labels.lot'));
    await expect.poll(() => lots.evaluateAll((inputs) => inputs.map((i) => (i as HTMLInputElement).value)))
      .toEqual(expect.arrayContaining([lotA.lot, lotB.lot, RECEIPT_1.articaine.lot]));
    await shot(page, MODULE, 'r1-etiquettes');
    await expectPdf(page, (url) => url.includes('/api/catalog/labels'), () => screen.getByRole('button', { name: exact(m('labels.pdf')) }).click());
  });

  await test.step('Achats › Réceptions › R1 : validée, écarts enregistrés', async () => {
    await openMenu(page, 'receipts');
    await row(page, r1).click();
    await expectStatus(page, m('documents.statuses.Validated'));
    await expect(receiptCard(page, gants.sku, lotB.lot)).toContainText(m('purchasing.discrepancies.Damaged'));
    await expect(receiptCard(page, articaine.sku)).toContainText(m('purchasing.discrepancies.Missing'));
    await expect(cardFigure(receiptCard(page, articaine.sku), m('purchasing.received'))).toContainText(qty(RECEIPT_1.articaine.received));
    await shot(page, MODULE, 'r1-validee');
  });

  await test.step('Reliquat : CF-1 « Partiellement reçue », reçu 60 / 18 / 3', async () => {
    await openOrder(page);
    await expectStatus(page, m('documents.statuses.PartiallyReceived'));
    const accepted = [RECEIPT_1.accepted.gants, RECEIPT_1.accepted.articaine, RECEIPT_1.accepted.thermometre];
    for (const [i, line] of PURCHASE_ORDER.lines.entries()) {
      const cells = lineRows(page, line.product.sku).getByRole('cell');
      await expect(cells.nth(1)).toHaveText(qty(line.quantity));
      await expect(cells.nth(2)).toHaveText(qty(accepted[i]!));
    }
    await shot(page, MODULE, 'reliquat-commande');
  });

  await test.step('Comptable · CUMP après R1 (Stock › Niveaux de stock)', async () => {
    await switchUser(page, 'compta');
    await checkValuation(page, VALUATION.afterR1, 'cump-apres-r1');
  });

  await test.step('Magasinier · R2 : la réception du reliquat attend 40 / 2 / 2', async () => {
    await switchUser(page, 'magasin');
    await openOrder(page);
    await receive(page);
    const remaining = [RECEIPT_1.remaining.gants, RECEIPT_1.remaining.articaine, RECEIPT_1.remaining.thermometre];
    for (const [i, line] of PURCHASE_ORDER.lines.entries()) {
      await expect(cardFigure(receiptCard(page, line.product.sku), m('purchasing.receipts.expected'))).toContainText(qty(remaining[i]!));
    }
    await shot(page, MODULE, 'r2-reliquat-attendu');
  });

  await test.step(`R2 · scan du reliquat (gants ${RECEIPT_2.gants.lot}, articaïne ${RECEIPT_2.articaine.lot}, ${RECEIPT_2.serials.join(', ')})`, async () => {
    await putAwayOn(page, PUT_AWAY);
    const g = RECEIPT_2.gants;
    await receiptScan(page, gs1({ ean: gants.ean, expiry: g.expiry, lot: g.lot }));
    await blurSave(page, receivedInput(receiptCard(page, gants.sku, g.lot)), g.received);
    const a = RECEIPT_2.articaine;
    for (let i = 0; i < a.received; i++) await receiptScan(page, gs1({ ean: articaine.ean, expiry: a.expiry, lot: a.lot }));
    await expect(receivedInput(receiptCard(page, articaine.sku, a.lot))).toHaveValue(String(a.received));
    for (const serial of RECEIPT_2.serials) await receiptScan(page, gs1({ ean: thermometre.ean, serial }));
    await expect(receiptCard(page, thermometre.sku)).toContainText(`${m('stock.serials')} (2/2)`);
    await expect(progress(page)).toContainText(`${qty(44)} / ${qty(44)}`);
    await shot(page, MODULE, 'r2-scannee');
  });

  await test.step('R2 · Valider (étiquettes plus tard) → CF-1 « Reçue »', async () => {
    await validateReceipt(page);
    await dialog(page).getByRole('button', { name: exact(m('purchasing.receipts.later')) }).click();
    await expectStatus(page, m('documents.statuses.Validated'));
    await openOrder(page);
    await expectStatus(page, m('documents.statuses.Received'));
    for (const line of PURCHASE_ORDER.lines) await expect(lineRows(page, line.product.sku).getByRole('cell').nth(2)).toHaveText(qty(line.quantity));
    await shot(page, MODULE, 'commande-recue');
  });

  await test.step('Comptable · CUMP après R2 : stock 100 / 20 / 5, valeur 8 850,00', async () => {
    await switchUser(page, 'compta');
    await checkValuation(page, VALUATION.afterR2, 'cump-apres-r2');
  });

  await test.step('Facture fournisseur FF-1 : brouillon depuis R1 + R2', async () => {
    // REC-06 workaround: the screens invoice one receipt at a time (« Facture fournisseur » on a receipt) and a draft invoice
    // cannot take a second receipt; FF-1 covers R1 + R2, which only the API offers (from-receipts takes a list).
    // The draft is created there, everything else is done on screen.
    const receipts = await call<{ items: { id: string; partnerName: string; status: string }[] }>(page.request, 'GET', '/purchasing/receipts?pageSize=50');
    const ids = receipts.items.filter((r) => r.partnerName === SUPPLIER.name && r.status === 'Validated').map((r) => r.id);
    expect(ids, 'R1 and R2 validated').toHaveLength(2);
    await call(page.request, 'POST', '/purchasing/invoices/from-receipts', { receiptIds: ids });

    await openMenu(page, 'supplierInvoices');
    await expectTitle(page, m('purchasing.invoices.title'));
    await openFromList(page, SUPPLIER.name, m('documents.statuses.Draft'));
    await expectStatus(page, m('documents.statuses.Draft'));
    // One line per receipt line, at the receipt cost: 3 glove lots, 2 anaesthetic lines, 2 thermometer lines.
    await expect(lineRows(page, gants.sku)).toHaveCount(3);
    await expectTotals(page, PURCHASE_ORDER.totalHt, PURCHASE_ORDER.totalTax, PURCHASE_ORDER.totalTtc);
    await shot(page, MODULE, 'ff1-brouillon');
  });

  await test.step(`FF-1 : réf. ${SUPPLIER_INVOICE.reference}, gants facturés ${SUPPLIER_INVOICE.glovesPrice},00 → Valider`, async () => {
    await labelled(screen, m('purchasing.invoices.supplierRef')).locator('input').fill(SUPPLIER_INVOICE.reference);
    const gloves = lineRows(page, gants.sku);
    for (let i = 0; i < 3; i++) await setLine(gloves.nth(i), { price: SUPPLIER_INVOICE.glovesPrice });
    await expectTotals(page, SUPPLIER_INVOICE.totalHt, SUPPLIER_INVOICE.totalTax, SUPPLIER_INVOICE.totalTtc);
    await shot(page, MODULE, 'ff1-prix-factures');
    await screen.getByRole('button', { name: exact(m('common.validate')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await expectStatus(page, m('documents.statuses.Validated'));
    await expect(screen.getByText(`${m('documents.balance')}:`, { exact: false }).first()).toContainText(money(SUPPLIER_INVOICE.totalTtc));
    await shot(page, MODULE, 'ff1-validee');
  });

  await test.step('Achats › Écarts de prix d\'achat : +2,00 par boîte de gants, CUMP 40,00 → 42,00', async () => {
    await openMenu(page, 'priceVariances');
    await expectTitle(page, m('purchasing.priceVariances.title'));
    const variances = row(page, gants.sku);
    // One row per invoiced glove lot; every unit is still in stock, so the whole difference goes into the CUMP.
    await expect(variances).toHaveCount(3);
    for (let i = 0; i < 3; i++) {
      await expect(variances.nth(i).getByRole('cell').nth(6)).toHaveText(amount(SUPPLIER_INVOICE.unitDifference));
      await expect(variances.nth(i).getByRole('cell').nth(9)).toHaveText(amount(0));
    }
    await expect(variances.filter({ hasText: `→ ${amount(VALUATION.afterInvoice.gants.cump)}` })).toHaveCount(1);
    const revalued = await variances.evaluateAll((rows) => rows.map((r) => r.querySelectorAll('td')[8]?.textContent ?? ''));
    const total = revalued.reduce((sum, text) => sum + Number(text.replace(/[\s  ]/g, '').replace(',', '.')), 0);
    expect(total, 'stock revaluation of the gloves').toBeCloseTo(200, 2);
    await shot(page, MODULE, 'ecarts-de-prix');
  });

  await test.step('CUMP après FF-1 : gants 42,00, valeur du stock 9 050,00', async () => {
    await checkValuation(page, VALUATION.afterInvoice, 'cump-apres-ff1');
  });

  await test.step(`Avoir fournisseur AF-1 (Remise, réf. ${SUPPLIER_CREDIT.reference}) : 100,00 HT sur l'articaïne`, async () => {
    // A stand-alone discount (not « Avoir (remise) » from FF-1): without a receipt line it leaves the stock and the
    // CUMP untouched, as SCENARIO.md expects; it is then allocated to FF-1.
    // REC-05 workaround: the Comptable role cannot look products up (scan answers « Code inconnu », the product picker
    // stays empty), so the credit note is entered by the buyer, who has the same right on supplier invoices.
    await switchUser(page, 'achats');
    await openMenu(page, 'supplierCreditNotes');
    await expectTitle(page, m('purchasing.creditNotes.title'));
    await screen.getByRole('link', { name: exact(m('purchasing.creditNotes.new')) }).click();
    await pickRemote(page, labelled(screen, m('purchasing.supplier')).getByRole('combobox'), 'DentaPro', SUPPLIER.name);
    await expect(labelled(screen, m('purchasing.creditNotes.type')).getByRole('combobox')).toHaveText(m('purchasing.creditNotes.types.Discount'));
    await screen.getByLabel(m('purchasing.creditNotes.supplierRef')).fill(SUPPLIER_CREDIT.reference);
    await screen.getByLabel(new RegExp(`^\\s*${m('purchasing.creditNotes.reason')}`)).fill(SUPPLIER_CREDIT.reason);
    await scanToAdd(page, SUPPLIER_CREDIT.product.ean, SUPPLIER_CREDIT.product.sku);
    await setLine(lineRows(page, SUPPLIER_CREDIT.product.sku), { quantity: SUPPLIER_CREDIT.quantity, price: SUPPLIER_CREDIT.price });
    await expectTotals(page, SUPPLIER_CREDIT.totalHt, SUPPLIER_CREDIT.totalTax, SUPPLIER_CREDIT.totalTtc);
    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    await expect(page).toHaveURL(/\/purchasing\/credit-notes\/[0-9a-f-]{36}$/);
    await shot(page, MODULE, 'af1-brouillon');

    await screen.getByRole('button', { name: exact(m('common.validate')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await expectStatus(page, m('documents.statuses.Validated'));
    await expect(screen.getByText(`${m('purchasing.creditNotes.available')}:`).first()).toContainText(money(SUPPLIER_CREDIT.totalTtc));
    // The discount is not in stock: it is a price variance (gain), not a revaluation.
    await expect(screen.getByRole('link').filter({ hasText: m('purchasing.priceVariances.amount') })).toContainText(money(-SUPPLIER_CREDIT.totalHt));
  });

  await test.step('AF-1 : Imputer sur FF-1', async () => {
    await screen.getByRole('button', { name: exact(m('purchasing.creditNotes.allocate')) }).click();
    await dialog(page).getByRole('button', { name: exact(m('payments.allocate')) }).click();
    await expect(dialog(page)).toBeHidden();
    await expect(screen.getByText(m('purchasing.creditNotes.allocations'))).toBeVisible();
    await expect(screen.getByText(`${m('purchasing.creditNotes.allocatedAmount')}:`).first()).toContainText(money(SUPPLIER_CREDIT.totalTtc));
    await shot(page, MODULE, 'af1-imputee');
  });

  await test.step('Contrôles : CUMP inchangé, FF-1 reste dû 10 285,00, solde DentaPro 10 285,00', async () => {
    await switchUser(page, 'compta'); // REC-05 workaround: back to the accountant, who sees the valuation.
    await checkValuation(page, VALUATION.afterInvoice, 'cump-apres-af1');

    await openMenu(page, 'supplierInvoices');
    // Settled in part by AF-1: the invoice is now « Partiellement payée ».
    await openFromList(page, SUPPLIER.name, m('documents.statuses.PartiallyPaid'));
    await expect(screen.getByText(`${m('purchasing.creditNotes.credited')}:`).first()).toContainText(money(SUPPLIER_CREDIT.totalTtc));
    await expect(screen.getByText(`${m('documents.balance')}:`).first()).toContainText(money(SUPPLIER_CREDIT.supplierBalance));
    await shot(page, MODULE, 'ff1-reste-du');

    await openMenu(page, 'suppliers');
    await expect(row(page, SUPPLIER.name)).toContainText(amount(SUPPLIER_CREDIT.supplierBalance));
    await shot(page, MODULE, 'solde-dentapro');
  });
});
