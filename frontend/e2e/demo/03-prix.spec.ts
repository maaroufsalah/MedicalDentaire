import { expect, test } from '@playwright/test';
import {
  amount, choose, dialog, exact, expectNotListed, expectSaved, expectTitle, fill, formItem, guidePassword, m, main, openMenu, pickRemote, row,
  saveDialog, shot, signIn,
} from './demo-helpers';
import { PRICE_LISTS } from './scenario';

// SCENARIO.md §3 — price lists with quantity breaks, then one list per customer type.
const MODULE = '03-prix';
test.describe.configure({ mode: 'serial' });

test('03 · Prix : listes Cabinets et Cliniques, paliers de quantité, liste par type de client', async ({ page }) => {
  guidePassword();
  const screen = main(page);
  // The list switcher on the left: one button per list ("Cabinets / CAB · 5 prix").
  const listButton = (name: string) => screen.getByRole('button').filter({ hasText: new RegExp(`^\\s*${name}`) });

  await test.step('Connexion administrateur', async () => {
    await signIn(page, 'admin');
  });

  await test.step('Catalogue › Listes de prix : la liste est vide', async () => {
    await openMenu(page, 'priceLists');
    await expectTitle(page, m('priceLists.title'));
    for (const list of PRICE_LISTS) await expectNotListed(listButton(list.name), list.name, `Price list ${list.name}`);
  });

  for (const list of PRICE_LISTS) {
    await test.step(`Catalogue › Listes de prix › Nouvelle liste : ${list.name}`, async () => {
      await screen.getByRole('button', { name: exact(m('priceLists.newList')) }).click();
      const box = dialog(page);
      await fill(box, m('common.code'), list.code);
      await fill(box, m('common.name'), list.name);
      await saveDialog(page);
      await listButton(list.name).click();

      for (const item of list.prices) {
        await screen.getByRole('button', { name: exact(m('priceLists.addPrice')) }).click();
        const priceBox = dialog(page);
        await pickRemote(page, formItem(priceBox, m('priceLists.product')).getByRole('combobox'), item.product.sku);
        await fill(priceBox, m('priceLists.priceHt'), item.price);
        await fill(priceBox, m('priceLists.fromQty'), item.from);
        await saveDialog(page);
      }

      // Every break is on its own line: product, "from" quantity and price.
      for (const item of list.prices) {
        await expect(row(page, item.product.sku).filter({ hasText: amount(item.price) }).first()).toBeVisible();
      }
      await expect(row(page, list.prices[0].product.sku)).toHaveCount(list.prices.filter((p) => p.product.sku === list.prices[0].product.sku).length);
      await expect(listButton(list.name)).toContainText(m('priceLists.items').replace('{count}', String(list.prices.length)));
      await shot(page, MODULE, `liste-${list.code.toLowerCase()}`);
    });
  }

  await test.step('Tiers › Clients › Listes de prix par type', async () => {
    await openMenu(page, 'customers');
    await expectTitle(page, m('partners.customers.title'));
    await screen.getByRole('button', { name: exact(m('partners.typePriceLists')) }).click();
    const box = dialog(page);
    // One select per customer type, next to the type's name.
    const selectFor = (type: string) => box.getByText(m(`partners.types.${type}`), { exact: true }).locator('xpath=..').getByRole('combobox');
    for (const list of PRICE_LISTS) await choose(page, selectFor(list.customerType), list.name);
    await shot(page, MODULE, 'listes-par-type');
    await box.getByRole('button', { name: exact(m('common.save')) }).click();
    await expectSaved(page);
    await expect(box).toBeHidden();

    // Reopen: the mapping is stored.
    await screen.getByRole('button', { name: exact(m('partners.typePriceLists')) }).click();
    for (const list of PRICE_LISTS) await expect(selectFor(list.customerType)).toContainText(list.name);
    await dialog(page).getByRole('button', { name: exact(m('common.cancel')) }).click();
  });
});
