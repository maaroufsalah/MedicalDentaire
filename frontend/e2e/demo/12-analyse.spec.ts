import { expect, test, type Page } from '@playwright/test';
import { amount, exact, expectTitle, guidePassword, m, main, openMenu, row, shot, signIn, switchUser } from './demo-helpers';
import { expectClosingBalance, expectLevel, expectLot, kpi, lotsInStock, openStatement, serialsInStock, tile } from './helpers-sales';
import { ANALYSIS, ATLAS, BENALI, PRODUCTS, SUPPLIER } from './scenario';

// SCENARIO.md §12 — every figure of the analysis table, read on the screens that show it: dashboard, stock levels,
// accounting journals, VAT, stamp duty and account statements. Two facts no screen lists are read through the API (noted).
const MODULE = '12-analyse';
test.describe.configure({ mode: 'serial' });

const { gants, thermometre } = PRODUCTS;

async function journalTotals(page: Page, tab: string, total: number) {
  await main(page).getByRole('tab', { name: exact(tab) }).click();
  await expect(tile(main(page), m('accounting.columns.debit'))).toHaveText(amount(total));
  await expect(tile(main(page), m('accounting.columns.credit'))).toHaveText(amount(total));
  await expect(tile(main(page), m('accounting.journals.balance'))).toHaveText(amount(0));
}

test('12 · Analyse : tableau de bord, stock final, journaux, TVA, droit de timbre et soldes', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion administrateur', async () => {
    await signIn(page, 'admin');
  });

  await test.step('Tableau de bord : CA HT, marge brute, valeur du stock, top produits du mois', async () => {
    await openMenu(page, 'dashboard');
    await expectTitle(page, m('dashboard.title'));
    // CA HT = FA-1 + FA-2 + FA-3 + comptoir − AV-1.
    await expect(kpi(page, m('dashboard.kpi.month'))).toContainText(amount(ANALYSIS.revenueHt));
    const margin = kpi(page, m('dashboard.kpi.marginMonth'));
    await expect(margin).toContainText(amount(ANALYSIS.margin));
    await expect(margin).toContainText(ANALYSIS.marginRate);
    await expect(margin).toContainText(amount(ANALYSIS.cost));
    await expect(kpi(page, m('dashboard.kpi.stockValue'))).toContainText(amount(ANALYSIS.stockValue));
    // The top list adds invoice lines: gloves 3 900,00 before the credit note (3 790,00 net is not shown on any screen).
    for (const top of ANALYSIS.top) await expect(row(page, top.product.name)).toContainText(amount(top.revenue));
    await shot(page, MODULE, 'tableau-de-bord');
  });

  await test.step('Stock › Niveaux de stock : quantités finales, CUMP et valeur', async () => {
    await openMenu(page, 'stockLevels');
    await expect(tile(screen, m('stock.stockValue'))).toContainText(amount(ANALYSIS.stockValue));
    for (const s of ANALYSIS.stock) {
      await expectLevel(page, s.product.sku, s.qty, 0, s.qty);
      // Columns with the valuation right: produit, physique, réservé, disponible, min, CUMP, valeur, état.
      const cells = row(page, s.product.sku).getByRole('cell');
      await expect(cells.nth(5)).toHaveText(amount(s.cump));
      await expect(cells.nth(6)).toHaveText(amount(s.value));
    }
    await expectLot(page, gants.sku, ANALYSIS.glovesLot, ANALYSIS.stock[0].qty);
    await shot(page, MODULE, 'stock-final');
    await page.keyboard.press('Escape');

    // API (no screen lists the serials in stock, and the lot detail also lists emptied lots): what is left on the shelves.
    expect(await lotsInStock(page, gants.sku)).toEqual({ [ANALYSIS.glovesLot]: ANALYSIS.stock[0].qty });
    expect(await serialsInStock(page, thermometre.sku)).toEqual([ANALYSIS.lastSerial]);
  });

  await test.step('Comptable : Comptabilité › Journaux comptables (équilibrés, ventes et achats)', async () => {
    await switchUser(page, 'compta');
    await openMenu(page, 'journals');
    await expectTitle(page, m('accounting.journals.title'));
    await expect(tile(screen, m('accounting.journals.balance'))).toHaveText(amount(0));
    await shot(page, MODULE, 'journaux');
    await journalTotals(page, m('accounting.journals.kinds.Sales'), ANALYSIS.journals.sales);
    await shot(page, MODULE, 'journal-ventes');
    await journalTotals(page, m('accounting.journals.kinds.Purchases'), ANALYSIS.journals.purchases);
  });

  await test.step('Comptabilité › TVA : collectée 1 306,60, déductible 0,00 (FF-1 pas encore payée)', async () => {
    await openMenu(page, 'vat');
    await expectTitle(page, m('accounting.vat.title'));
    await expect(tile(screen, m('accounting.vat.totalHt'))).toHaveText(amount(ANALYSIS.vatCollected.ht));
    await expect(tile(screen, m('accounting.vat.totalCollected'))).toHaveText(amount(ANALYSIS.vatCollected.tax));
    await shot(page, MODULE, 'tva-collectee');
    await screen.getByRole('tab', { name: exact(m('accounting.vat.deductible')) }).click();
    await expect(tile(screen, m('accounting.vat.totalDeductible'))).toHaveText(amount(ANALYSIS.vatDeductible.tax));
    await expect(tile(screen, m('accounting.vat.totalHt'))).toHaveText(amount(ANALYSIS.vatDeductible.ht));
    await shot(page, MODULE, 'tva-deductible');
  });

  await test.step('Comptabilité › Droit de timbre : 3,04 + 11,33 + 1,00 = 15,37', async () => {
    await openMenu(page, 'stampDuty');
    await expectTitle(page, m('accounting.stamp.title'));
    await expect(tile(screen, m('accounting.stamp.count'))).toHaveText(String(ANALYSIS.stampDuty.count));
    await expect(tile(screen, m('accounting.stamp.total'))).toHaveText(amount(ANALYSIS.stampDuty.total));
    for (const r of ANALYSIS.stampDuty.rows) await expect(row(page, r.customer)).toContainText(amount(r.duty));
    await shot(page, MODULE, 'droit-de-timbre');
  });

  await test.step('Relevés : Benali 0,00, Atlas 0,00, DentaPro 10 285,00 dû', async () => {
    await openStatement(page, 'customers', BENALI.name);
    await expectClosingBalance(page, 0);
    await openStatement(page, 'customers', ATLAS.name);
    await expectClosingBalance(page, 0);
    await shot(page, MODULE, 'releve-atlas');
    await openStatement(page, 'suppliers', SUPPLIER.name);
    await expectClosingBalance(page, ANALYSIS.supplierBalance);
    await shot(page, MODULE, 'releve-dentapro');
  });
});
