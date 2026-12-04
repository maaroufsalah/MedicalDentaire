import { expect, test } from '@playwright/test';
import {
  GUIDE_DOMAIN, account, asset, choose, exact, expectNotListed, expectSaved, expectTitle, field, fill, guidePassword, m, main, openMenu, row,
  saveDialog, searchList, shot, signIn, signOut, toggle, dialog,
} from './demo-helpers';

// SCENARIO.md §1 — the administrator sets the company up and creates the team.
const MODULE = '01-utilisateurs';
test.describe.configure({ mode: 'serial' });

const role = (key: string) => m(`settings.users.roleNames.${key}`);
const DRIVER_ROLE = 'Livreur';

// Fictitious people; the e-mail local part is the account name used by the other modules.
const TEAM = [
  { login: 'magasin', name: 'Youssef Alaoui', role: role('Warehouse') },
  { login: 'stock', name: 'Nadia Berrada', role: role('StockManager') },
  { login: 'achats', name: 'Hamza Tazi', role: role('Purchasing') },
  { login: 'ventes', name: 'Salma Idrissi', role: role('Sales') },
  { login: 'caisse', name: 'Omar Fassi', role: role('Cashier') },
  { login: 'compta', name: 'Leila Chraibi', role: role('Accounting') },
  { login: 'livreur', name: 'Rachid Amrani', role: DRIVER_ROLE },
] as const;

test('01 · Administrateur : société, TVA, droit de timbre, rôles et utilisateurs', async ({ page }) => {
  guidePassword();
  const screen = main(page);

  await test.step('Connexion administrateur', async () => {
    await signIn(page, 'admin');
    await shot(page, MODULE, 'connexion-admin');
  });

  await test.step('Paramètres › Société : identité légale et logo', async () => {
    await openMenu(page, 'company');
    await expectTitle(page, m('settings.company.title'));
    const company = { legalName: 'MD Distribution SARL', ice: '002345678000012', identifiantFiscal: '45678912', rc: 'Casablanca 456789',
      patente: '34567812', cnss: '7654321', address: '12 rue des Orangers', city: 'Casablanca' } as const;
    for (const [key, value] of Object.entries(company)) await fill(screen, m(`settings.company.${key}`), value);

    // The logo has its own upload endpoint: pick the file through the visible button, as a user does.
    const chooser = page.waitForEvent('filechooser');
    // The company card comes first; the « Identité visuelle » block has the same button for the same logo.
    await screen.getByRole('button', { name: exact(m('settings.company.uploadLogo')) }).first().click();
    const logoSaved = page.waitForResponse((r) => r.url().endsWith('/api/settings/company/logo') && r.request().method() === 'POST');
    await (await chooser).setFiles(asset('logo-md.png'));
    expect((await logoSaved).ok(), 'logo upload').toBeTruthy();
    await expect(page.getByText(m('settings.company.logoSaved')).first()).toBeVisible();
    await expect(screen.getByRole('img', { name: m('settings.company.logoFileId') })).toBeVisible();

    // Wait for the profile itself to be saved: the logo toast above must not be taken for it.
    const profileSaved = page.waitForResponse((r) => r.url().endsWith('/api/settings/company') && r.request().method() === 'PUT');
    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    expect((await profileSaved).ok(), 'company profile saved').toBeTruthy();
    await expectSaved(page);
    await page.reload();
    await expect(field(screen, m('settings.company.legalName'))).toHaveValue(company.legalName);
    await expect(field(screen, m('settings.company.ice'))).toHaveValue(company.ice);
    await expect(screen.getByRole('img', { name: m('settings.company.logoFileId') })).toBeVisible();
    await shot(page, MODULE, 'societe');
  });

  await test.step('Paramètres › TVA et conditions : taux par défaut 20 % et numérotation', async () => {
    await openMenu(page, 'taxes');
    await expectTitle(page, m('settings.taxes.title'));
    await expect(row(page, 'TVA 20 %')).toContainText(m('settings.taxes.default'));
    await shot(page, MODULE, 'tva');
    await screen.getByRole('tab', { name: exact(m('settings.taxes.tabs.sequences')) }).click();
    await shot(page, MODULE, 'numerotation');
  });

  await test.step('Paramètres › Comptabilité et conformité : droit de timbre 0,25 %', async () => {
    await openMenu(page, 'accountingSettings');
    await expectTitle(page, m('accountingSettings.title'));
    const switchOf = (key: string) => screen.getByRole('switch', { name: exact(m(`accountingSettings.stampDuty.${key}`)) });
    await toggle(switchOf('enabled'), true);
    await fill(screen, m('accountingSettings.stampDuty.rate'), '0,25');
    await choose(page, field(screen, m('accountingSettings.stampDuty.rounding')), m('accountingSettings.stampDuty.roundings.Cent'));
    await toggle(switchOf('chargedToCustomer'), true);
    await screen.getByRole('button', { name: exact(m('common.save')) }).click();
    await expectSaved(page);
    await page.reload();
    await expect(switchOf('enabled')).toHaveAttribute('aria-checked', 'true');
    await expect(field(screen, m('accountingSettings.stampDuty.rate'))).toHaveValue('0.25');
    await expect(field(screen, m('accountingSettings.stampDuty.rounding'))).toContainText(m('accountingSettings.stampDuty.roundings.Cent'));
    await shot(page, MODULE, 'droit-de-timbre');
  });

  await test.step('Paramètres › Utilisateurs et rôles : rôle Livreur', async () => {
    await openMenu(page, 'users');
    await expectTitle(page, m('settings.users.title'));
    await screen.getByRole('tab', { name: exact(m('settings.users.tabs.roles')) }).click();
    await expect(row(page, role('Administrator'))).toBeVisible();
    await expectNotListed(screen.getByRole('row'), new RegExp(`^\\s*${DRIVER_ROLE}`), `Role ${DRIVER_ROLE}`);

    await screen.getByRole('button', { name: exact(m('settings.users.newRole')) }).click();
    const box = dialog(page);
    await fill(box, m('common.name'), DRIVER_ROLE);
    await box.getByRole('checkbox', { name: exact(m('permissions.actions.Deliveries_Drive')) }).check();
    await shot(page, MODULE, 'role-livreur');
    await saveDialog(page);
    // One permission only: the column shows the count.
    await expect(row(page, DRIVER_ROLE).getByRole('cell').nth(1)).toHaveText('1');
    await shot(page, MODULE, 'roles');
  });

  await test.step('Paramètres › Utilisateurs et rôles : les 7 comptes de l’équipe', async () => {
    await screen.getByRole('tab', { name: exact(m('settings.users.tabs.users')) }).click();
    await searchList(page, GUIDE_DOMAIN);
    await expect(screen.getByRole('row').filter({ hasText: `@${GUIDE_DOMAIN}` }),
      'Only admin@ may exist before the demo: the "Démo Guide" tenant is not fresh, run reset-demo first.').toHaveCount(1);

    for (const person of TEAM) {
      await screen.getByRole('button', { name: exact(m('settings.users.newUser')) }).click();
      const box = dialog(page);
      await fill(box, m('settings.users.email'), account(person.login).email);
      await fill(box, m('common.name'), person.name);
      await fill(box, m('settings.users.password'), guidePassword());
      await box.getByRole('checkbox', { name: exact(person.role) }).check();
      await saveDialog(page);
      await expect(row(page, account(person.login).email)).toContainText(person.role);
    }
    await expect(screen.getByRole('row').filter({ hasText: `@${GUIDE_DOMAIN}` })).toHaveCount(TEAM.length + 1);
    await shot(page, MODULE, 'utilisateurs');
  });

  await test.step('Contrôle : le livreur ne voit que « Ma tournée »', async () => {
    await signOut(page);
    await signIn(page, 'livreur');
    const links = page.locator('nav').getByRole('link');
    await expect(links).toHaveCount(1);
    await expect(links.first()).toHaveText(exact(m('nav.myRoute')));
    await shot(page, MODULE, 'menu-livreur');
    await signOut(page);
  });
});
