import { expect, test } from '@playwright/test';
import { amount, dialog, exact, expectTitle, gs1, guidePassword, m, main, openMenu, scan, shot, signIn } from './demo-helpers';
import { tile } from './helpers-sales';
import { COUNTER, PRODUCTS } from './scenario';

// SCENARIO.md §11 — the cashier opens CAISSE-1 with a 500,00 float, sells a thermometer (serial scan) and 5 boxes of gloves
// to a walk-in customer at the base price, is paid by card and cash (stamp duty on the cash part), then closes 1,00 short.
const MODULE = '11-caisse';
test.describe.configure({ mode: 'serial' });

const { gants, thermometre } = PRODUCTS;
const minusOne = /^\s*[-−]\s*1,00\s*$/;

test('11 · Caisse : ouverture, vente comptoir au scan, paiement mixte, clôture avec écart', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion caissier', async () => {
    await signIn(page, 'caisse');
  });

  await test.step('Caisse et paiements › Vente comptoir › Ouvrir la caisse : fond 500,00', async () => {
    await openMenu(page, 'pos');
    await expectTitle(page, m('pos.title'));
    await expect(screen.getByText(m('pos.closed'), { exact: true })).toBeVisible();
    await screen.getByRole('button', { name: exact(m('cash.registers.openSession')) }).click();
    const box = dialog(page);
    await box.locator('#opening-float').fill(String(COUNTER.openingFloat));
    await shot(page, MODULE, 'ouverture');
    await box.getByRole('button', { name: exact(m('cash.registers.openSession')) }).click();
    await expect(box).toBeHidden();
    await expect(page.getByPlaceholder(m('pos.searchHint'))).toBeVisible();
  });

  await test.step('Scan : thermomètre TH-0004 (numéro de série) et 5 boîtes de gants, client comptoir au prix de base', async () => {
    await scan(page, m('pos.searchHint'), gs1({ ean: thermometre.ean, serial: COUNTER.serial }));
    await expect(screen.getByRole('list', { name: m('pos.serials') }).getByText(COUNTER.serial)).toBeVisible();
    await scan(page, m('pos.searchHint'), gants.ean);
    // The quantity of a line is typed on the keypad dialog.
    await screen.getByRole('button', { name: exact(m('pos.ticket.quantity')) }).last().click();
    const qty = dialog(page);
    await qty.getByRole('textbox', { name: exact(m('pos.ticket.quantity')) }).fill(String(COUNTER.gloves));
    await qty.getByRole('button', { name: exact(m('common.confirm')) }).click();
    await expect(qty).toBeHidden();

    const summary = screen.locator('dl').last();
    await expect(summary.locator('div').filter({ hasText: m('pos.ticket.totalHt') }).first()).toContainText(amount(COUNTER.ht));
    await expect(summary.locator('div').filter({ hasText: m('pos.ticket.totalTax') }).first()).toContainText(amount(COUNTER.tax));
    await expect(summary.locator('div').filter({ hasText: m('pos.toPay') }).first()).toContainText(amount(COUNTER.ttc));
    await shot(page, MODULE, 'panier');
  });

  await test.step('Paiement mixte : carte 500,00 + espèces 400,00 + timbre 1,00 (reçu 500, rendu 99,00)', async () => {
    // The button also shows its keyboard shortcut ("Payer F9").
    await screen.getByRole('button', { name: new RegExp(`^\\s*${m('pos.actions.pay')}`) }).click();
    const pay = page.getByRole('dialog', { name: m('pos.pay.title') });
    const entry = pay.getByRole('textbox', { name: exact(m('pos.pay.amount')) });
    await entry.fill(String(COUNTER.card));
    await pay.getByRole('button', { name: exact(m('payments.methods.Card')) }).click();
    await entry.fill(String(COUNTER.cashGiven));
    await pay.getByRole('button', { name: exact(m('payments.methods.Cash')) }).click();

    // Stamp duty on the cash part only (400,00 × 0,25 % = 1,00), added to what the customer pays.
    await expect(pay).toContainText(m('pos.pay.stampDuty'));
    await expect(pay).toContainText(amount(COUNTER.stampDuty));
    await expect(pay).toContainText(amount(COUNTER.ttc + COUNTER.stampDuty));
    await expect(pay.locator('div').filter({ hasText: new RegExp(`^${m('pos.pay.change')}`) }).last()).toContainText(amount(COUNTER.change));
    await shot(page, MODULE, 'paiement-mixte');

    const sold = page.waitForResponse((r) => r.url().endsWith('/api/cash/pos') && r.request().method() === 'POST');
    await pay.getByRole('button', { name: new RegExp(`^\\s*${m('pos.pay.validate')}`) }).click();
    const response = await sold;
    expect(response.ok(), await response.text()).toBeTruthy();
    const receipt = (await response.json()) as { totalTtc: number; stampDuty: number; change: number };
    expect(receipt).toMatchObject({ totalTtc: COUNTER.ttc, stampDuty: COUNTER.stampDuty, change: COUNTER.change });

    const done = page.getByRole('dialog', { name: m('pos.pay.done') });
    await expect(done).toContainText(amount(COUNTER.ttc));
    await expect(done).toContainText(amount(COUNTER.stampDuty));
    await expect(done).toContainText(amount(COUNTER.change));
    await shot(page, MODULE, 'vente-enregistree');
    await done.getByRole('button', { name: exact(m('pos.pay.newSale')) }).click();
    await expect(done).toBeHidden();
  });

  await test.step('Session › Clôturer la caisse : attendu 901,00, compté 900,00, écart −1,00', async () => {
    await screen.getByRole('link', { name: exact(m('pos.exit')) }).click();
    await expect(page).toHaveURL(/\/cash\/sessions\/[0-9a-f-]{36}$/);
    await expect(tile(screen, m('cash.openingFloat'))).toContainText(amount(COUNTER.openingFloat));
    await expect(tile(screen, m('cash.expected'))).toContainText(amount(COUNTER.expected));
    await expect(screen).toContainText(`${m('payments.methods.Card')}: ${amount(COUNTER.card)}`);
    await shot(page, MODULE, 'session-ouverte');

    await screen.getByRole('button', { name: exact(m('cash.sessions.close')) }).click();
    const box = dialog(page);
    await expect(box).toContainText(amount(COUNTER.expected));
    await box.locator('#counted').fill(String(COUNTER.counted));
    await expect(box.locator('div').filter({ hasText: m('cash.difference') }).last().locator('span').last()).toHaveText(minusOne);
    await shot(page, MODULE, 'cloture');
    await box.getByRole('button', { name: exact(m('cash.sessions.close')) }).click();
    await expect(box).toBeHidden();
    await expect(page.getByText(m('cash.sessions.closedToast')).first()).toBeVisible();

    await expect(tile(screen, m('cash.counted'))).toContainText(amount(COUNTER.counted));
    await expect(tile(screen, m('cash.difference'))).toHaveText(minusOne);
    await shot(page, MODULE, 'session-cloturee');
  });
});
