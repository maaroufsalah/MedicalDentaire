import { expect, test, type Page } from '@playwright/test';
import { amount, choose, dialog, exact, expectTitle, guidePassword, m, main, openMenu, pickRemote, shot, signIn } from './demo-helpers';
import { expectClosingBalance, format, labelled, openStatement } from './helpers-sales';
import { BENALI, BENALI_SETTLEMENT } from './scenario';

// SCENARIO.md §10 — the accountant records Benali's settlement of FA-1 and FA-2: a cheque, then cash with its stamp duty,
// each allocated oldest invoice first; the customer statement ends at 0,00.
const MODULE = '10-paiements';
test.describe.configure({ mode: 'serial' });

/** Opens « Nouvel encaissement » for Benali with the chosen method and amount, then lets it allocate (on blur). */
async function newReceipt(page: Page, method: string, value: number) {
  await main(page).getByRole('button', { name: exact(m('payments.newIn')) }).click();
  const box = dialog(page);
  await expect(box.getByRole('heading', { name: exact(m('payments.newIn')) })).toBeVisible();
  await pickRemote(page, labelled(box, m('payments.customer')), BENALI.name);
  await choose(page, labelled(box, m('payments.method')), method);
  const field = box.locator('#pay-amount');
  await field.fill(String(value));
  await field.press('Tab');
  return box;
}

/** The allocation input of the open invoice whose balance is shown. */
const allocationOf = (box: ReturnType<typeof dialog>, balance: number) =>
  box.getByRole('row').filter({ hasText: amount(balance) }).getByRole('textbox', { name: exact(m('payments.allocated')) });

async function save(page: Page, box: ReturnType<typeof dialog>) {
  const saved = page.waitForResponse((r) => r.url().endsWith('/api/payments/in') && r.request().method() === 'POST');
  await box.getByRole('button', { name: exact(m('common.save')) }).click();
  const response = await saved;
  expect(response.ok(), await response.text()).toBeTruthy();
  // The new payment opens in its detail dialog.
  const detail = dialog(page);
  await expect(detail.getByText(m('payments.allocations'), { exact: true })).toBeVisible();
  return detail;
}

test('10 · Paiements : chèque et espèces (droit de timbre), imputation et relevé soldé', async ({ page }) => {
  guidePassword();
  const { cheque, cash } = BENALI_SETTLEMENT;

  await test.step('Connexion comptable', async () => {
    await signIn(page, 'compta');
  });

  await test.step('Caisse et paiements › Paiements › Nouvel encaissement : chèque 3 000,00 sur FA-1', async () => {
    await openMenu(page, 'payments');
    await expectTitle(page, m('payments.title'));
    const box = await newReceipt(page, m('payments.methods.Cheque'), cheque.amount);
    await box.locator('#pay-ref').fill(cheque.number);
    for (const a of cheque.allocations) await expect(allocationOf(box, a.balance)).toHaveValue(String(a.allocated));
    await expect(box).toContainText(`${m('payments.allocated')}: ${amount(cheque.amount)}`);
    await shot(page, MODULE, 'cheque');

    const detail = await save(page, box);
    await expect(detail).toContainText(amount(cheque.amount));
    await expect(detail.getByRole('listitem')).toHaveCount(1);
    await detail.getByRole('button', { name: exact(m('common.close')) }).first().click();
    await expect(detail).toBeHidden();
  });

  await test.step('Nouvel encaissement : espèces 1 215,40 (timbre 3,04, le client remet 1 218,44) sur FA-1 et FA-2', async () => {
    // REC-03 workaround: the open invoices of the new receipt dialog are cached for up to 30 s, so right after the cheque
    // FA-1 still shows 3 119,00 due and the whole cash amount is allocated to it; reload to read the balances.
    await page.reload();
    const box = await newReceipt(page, m('payments.methods.Cash'), cash.amount);
    await expect(box.getByRole('status')).toHaveText(format(m('payments.stampDutyOnTop'), { duty: amount(cash.stampDuty), total: amount(cash.handedOver) }));
    for (const a of cash.allocations) await expect(allocationOf(box, a.balance)).toHaveValue(String(a.allocated));
    await expect(box).toContainText(`${m('payments.advance')}: ${amount(0)}`);
    await shot(page, MODULE, 'especes-timbre');

    const detail = await save(page, box);
    await expect(detail).toContainText(amount(cash.amount));
    await expect(detail).toContainText(m('payments.stampDuty'));
    await expect(detail).toContainText(amount(cash.stampDuty));
    await expect(detail).toContainText(m('payments.stampDutyPaidByCustomer'));
    await expect(detail.getByRole('listitem')).toHaveCount(2);
    await shot(page, MODULE, 'encaissement-especes');
    await detail.getByRole('button', { name: exact(m('common.close')) }).first().click();
  });

  await test.step('Tiers › Clients › Cabinet Dr Benali › Relevé : solde 0,00', async () => {
    await openStatement(page, 'customers', BENALI.name);
    await expectClosingBalance(page, 0);
    await shot(page, MODULE, 'releve-benali');
  });
});
