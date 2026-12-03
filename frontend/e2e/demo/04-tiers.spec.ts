import { expect, test } from '@playwright/test';
import {
  amount, choose, exact, expectAbsent, expectSaved, expectTitle, field, fill, guidePassword, m, main, openMenu, row, shot, signIn,
} from './demo-helpers';
import { CUSTOMERS, SUPPLIER } from './scenario';

// SCENARIO.md §4 — the supplier and the two customers, with their payment terms and credit limits.
const MODULE = '04-tiers';
test.describe.configure({ mode: 'serial' });

test('04 · Tiers : fournisseur DentaPro, clients Cabinet Dr Benali et Clinique Atlas', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion administrateur', async () => {
    await signIn(page, 'admin');
  });

  await test.step(`Tiers › Fournisseurs › Nouveau fournisseur : ${SUPPLIER.name}`, async () => {
    await openMenu(page, 'suppliers');
    await expectTitle(page, m('partners.suppliers.title'));
    await expectAbsent(page, SUPPLIER.name, `Supplier ${SUPPLIER.name}`);
    await screen.getByRole('link', { name: exact(m('partners.suppliers.new')) }).click();
    await expectTitle(page, m('partners.suppliers.new'));
    await fill(screen, m('common.name'), SUPPLIER.name);
    await fill(screen, m('partners.ice'), SUPPLIER.ice);
    await fill(screen, m('partners.city'), SUPPLIER.city);
    await choose(page, field(screen, m('partners.paymentTerm')), SUPPLIER.term);
    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    await expectSaved(page);
    await expect(page).toHaveURL(/\/partners\/suppliers\/[0-9a-f-]{36}$/);
    await expectTitle(page, SUPPLIER.name);
    await shot(page, MODULE, 'fournisseur-dentapro');

    await openMenu(page, 'suppliers');
    const line = row(page, SUPPLIER.name);
    await expect(line).toContainText(SUPPLIER.ice);
    await expect(line).toContainText(SUPPLIER.city);
  });

  for (const customer of CUSTOMERS) {
    await test.step(`Tiers › Clients › Nouveau client : ${customer.name}`, async () => {
      await openMenu(page, 'customers');
      await expectTitle(page, m('partners.customers.title'));
      await expectAbsent(page, customer.name, `Customer ${customer.name}`);
      await screen.getByRole('link', { name: exact(m('partners.customers.new')) }).click();
      await expectTitle(page, m('partners.customers.new'));
      await fill(screen, m('common.name'), customer.name);
      await choose(page, field(screen, m('partners.type')), m(`partners.types.${customer.type}`));
      await choose(page, field(screen, m('partners.paymentTerm')), customer.term);
      // No list on the customer sheet: the type's list (set in module 03) applies. The empty select reads "— Aucun —".
      await expect(field(screen, m('partners.priceList'))).toContainText(m('common.none'));
      await fill(screen, m('partners.creditLimit'), customer.creditLimit);
      await screen.getByRole('button', { name: exact(m('common.save')) }).click();
      await expectSaved(page);
      await expect(page).toHaveURL(/\/partners\/customers\/[0-9a-f-]{36}$/);
      await expectTitle(page, customer.name);
      await expect(field(screen, m('partners.creditLimit'))).toHaveValue(String(customer.creditLimit));
      await shot(page, MODULE, `client-${customer.type === 'Clinic' ? 'atlas' : 'benali'}`);
    });
  }

  await test.step('Tiers › Clients : contrôle de la liste', async () => {
    await openMenu(page, 'customers');
    for (const customer of CUSTOMERS) {
      const line = row(page, customer.name);
      await expect(line).toContainText(m(`partners.types.${customer.type}`));
      await expect(line).toContainText(amount(0));
    }
    await shot(page, MODULE, 'liste-clients');
  });
});
