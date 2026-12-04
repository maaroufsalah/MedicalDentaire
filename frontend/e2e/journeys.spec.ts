import { expect, test, type APIRequestContext, type Locator } from '@playwright/test';
import {
  addStock, apiLogin, call, confirmDialog, defaultWarehouse, exact, firstPartner, gs1, localeOf, login, messages, onHand, scan, shelf, today,
  unique, variantByCode, variantBySku, warehouse,
} from './helpers';
import { amount, pickRemote } from './demo/demo-helpers';
import { labelled } from './demo/helpers-sales';

// Business journeys through the real screens. Setup goes through the API to stay fast; the steps a user
// performs (scan, validate, issue, collect) go through the UI. Barcodes are the demo catalogue's.
const SALE_CODES = ['6110000010009', '6110000010122'];
const POS_CODES = ['6110000010122', '6110000010092'];
const SERIAL_SKU = 'OMR-M3-TENS';

test.describe('business journeys (fr)', () => {
  test.beforeEach(({}, info) => test.skip(info.project.name !== 'fr', 'Documents and the shared cash register: French run only.'));

  let cashSession: { api: APIRequestContext; id: string | null } | null = null;
  test.afterEach(async () => {
    if (!cashSession?.id) return;
    const { api, id } = cashSession;
    cashSession = null;
    const session = await call<{ status: string; expectedAmount: number }>(api, 'GET', `/cash/sessions/${id}`);
    if (session.status === 'Open') await call(api, 'POST', `/cash/sessions/${id}/close`, { countedAmount: session.expectedAmount, notes: 'E2E' });
  });

  test('reception by GS1 scan raises the stock level', async ({ page }) => {
    const m = messages('fr');
    const api = await login(page);
    const wh = await defaultWarehouse(api);
    const supplier = await firstPartner(api, 'suppliers');
    const variant = await variantBySku(api, 'MED-GNT-M');
    expect(variant.trackLots && variant.barcode, 'demo product MED-GNT-M is lot-tracked with a barcode').toBeTruthy();

    const order = await call<{ id: string }>(api, 'POST', '/purchasing/orders', {
      supplierId: supplier.id, warehouseId: wh.id, documentDate: today(), expectedDate: null, notes: 'E2E reception',
      lines: [{ id: null, variantId: variant.variantId, quantity: 1, unitPriceHt: 10, discountPercent: 0 }],
    });
    await call(api, 'POST', `/purchasing/orders/${order.id}/status`, { status: 'Confirmed' });
    const before = await onHand(api, variant.variantId, wh.id);

    await page.goto(`/purchasing/orders/${order.id}`);
    await page.getByRole('button', { name: exact(m('purchasing.orders.receive')) }).click();
    await expect(page).toHaveURL(/\/purchasing\/receipts\/[0-9a-f-]{36}$/);

    const lot = unique('E2E');
    const scanned = page.waitForResponse((r) => r.url().endsWith('/scan') && r.request().method() === 'POST');
    await scan(page, m('purchasing.receipts.scan'), gs1({ ean: variant.barcode!, expiry: '2028-06-30', lot }));
    expect((await scanned).ok()).toBeTruthy();

    const validate = page.getByRole('button', { name: exact(m('common.validate')) });
    await expect(validate).toBeEnabled();
    await validate.click();
    await confirmDialog(page, m('common.confirm'));
    await expect(page.getByText(m('purchasing.receipts.validated')).first()).toBeVisible();
    await page.getByRole('button', { name: exact(m('purchasing.receipts.later')) }).click();

    await expect.poll(() => onHand(api, variant.variantId, wh.id)).toBe(before + 1);
    const levels = await call<{ lotNumber: string | null; expiryDate: string | null; onHand: number }[]>(api, 'GET', `/stock/levels/${variant.variantId}?warehouseId=${wh.id}`);
    expect(levels.find((l) => l.lotNumber === lot)).toMatchObject({ onHand: 1, expiryDate: '2028-06-30' });
  });

  test('two lots on one order line, then the order and stock levels show the receipt without reloading', async ({ page }) => {
    const m = messages('fr');
    const api = await login(page);
    const wh = await defaultWarehouse(api);
    const supplier = await firstPartner(api, 'suppliers');
    const variant = await variantBySku(api, 'MED-GNT-M');
    const levelOf = async () => (await call<{ items: { sku: string; onHand: number }[] }>(api, 'GET', `/stock/levels?q=${variant.sku}`)).items.find((l) => l.sku === variant.sku)!.onHand;
    const order = await call<{ id: string; number: string }>(api, 'POST', '/purchasing/orders', {
      supplierId: supplier.id, warehouseId: wh.id, documentDate: today(), expectedDate: null, notes: 'E2E two lots',
      lines: [{ id: null, variantId: variant.variantId, quantity: 5, unitPriceHt: 10, discountPercent: 0 }],
    });
    await call(api, 'POST', `/purchasing/orders/${order.id}/status`, { status: 'Confirmed' });
    const before = await levelOf();

    // Stock levels are loaded (and cached) first; everything after is in-app navigation, never a page reload.
    await page.goto(`/stock/levels?q=${variant.sku}`);
    await expect(page.getByText(variant.sku, { exact: true }).first()).toBeVisible();
    await page.getByRole('link', { name: exact(m('nav.purchaseOrders')) }).first().click();
    await page.getByText(order.number, { exact: true }).first().click();
    await expect(page.getByText(m('documents.statuses.Confirmed')).first()).toBeVisible();
    await page.getByRole('button', { name: exact(m('purchasing.orders.receive')) }).click();
    await expect(page).toHaveURL(/\/purchasing\/receipts\/[0-9a-f-]{36}$/);

    // Two lots of the same ordered product: the second is attached to the order line, not reported as « not ordered ».
    for (const lot of [unique('E2E-A'), unique('E2E-B')]) {
      const scanned = page.waitForResponse((r) => r.url().endsWith('/scan') && r.request().method() === 'POST');
      await scan(page, m('purchasing.receipts.scan'), gs1({ ean: variant.barcode!, expiry: '2028-06-30', lot }));
      expect((await scanned).ok()).toBeTruthy();
    }
    await expect(page.getByText(m('purchasing.receipts.notOrdered').replace('{name}', variant.name))).toHaveCount(0);

    await page.getByRole('button', { name: exact(m('common.validate')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await expect(page.getByText(m('purchasing.receipts.validated')).first()).toBeVisible();
    await page.getByRole('button', { name: exact(m('purchasing.receipts.later')) }).click();

    // Back to the order (well within the 30 s cache): it must already be partially received.
    await page.goBack();
    await expect(page.getByText(m('documents.statuses.PartiallyReceived')).first()).toBeVisible();
    // The lines too, not just the status: the « Reçu » column (3rd) shows both lots.
    await expect(page.getByRole('row').filter({ hasText: variant.sku }).getByRole('cell').nth(2)).toHaveText(/^\s*2\s*$/);
    await page.goBack();
    await page.goBack();
    await expect(page).toHaveURL(/\/stock\/levels/);
    const after = before + 2;
    expect(await levelOf()).toBe(after);
    const row = page.getByRole('row').filter({ hasText: variant.sku });
    // The row's text concatenates its cells, so read the « Physique » cell (2nd column) on its own.
    // Thousands may be grouped with a (narrow) space in French.
    await expect(row.getByRole('cell').nth(1)).toHaveText(new RegExp(`^\\s*${String(after).replace(/\B(?=(\d{3})+(?!\d))/g, '\\s?')}\\s*$`));
  });

  test('one supplier invoice from several receipts of the same supplier', async ({ page }) => {
    const m = messages('fr');
    const api = await login(page);
    const wh = await defaultWarehouse(api);
    const supplier = await firstPartner(api, 'suppliers');
    const variant = await variantBySku(api, 'MED-GNT-M');
    const order = await call<{ id: string }>(api, 'POST', '/purchasing/orders', {
      supplierId: supplier.id, warehouseId: wh.id, documentDate: today(), expectedDate: null, notes: 'E2E invoice two receipts',
      lines: [{ id: null, variantId: variant.variantId, quantity: 2, unitPriceHt: 10, discountPercent: 0 }],
    });
    await call(api, 'POST', `/purchasing/orders/${order.id}/status`, { status: 'Confirmed' });
    const receipts: { id: string; number: string }[] = [];
    for (const lot of [unique('E2E-R1'), unique('E2E-R2')]) {
      const r = await call<{ id: string; number: string }>(api, 'POST', '/purchasing/receipts', { purchaseOrderId: order.id });
      await call(api, 'POST', `/purchasing/receipts/${r.id}/scan`, { variantId: variant.variantId, quantity: 1, lotNumber: lot, expiryDate: '2028-06-30' });
      await call(api, 'POST', `/purchasing/receipts/${r.id}/validate`);
      receipts.push(r);
    }

    await page.goto(`/purchasing/receipts/${receipts[0]!.id}`);
    await page.getByRole('button', { name: exact(m('purchasing.receipts.invoice')) }).click();
    const dialog = page.getByRole('dialog');
    await expect(dialog.getByText(m('purchasing.receipts.invoiceTitle'))).toBeVisible();
    await expect(dialog.getByRole('checkbox', { name: receipts[0]!.number })).toBeChecked();
    await dialog.getByRole('checkbox', { name: receipts[1]!.number }).check();
    await dialog.getByRole('button', { name: new RegExp(`^\\s*${m('purchasing.receipts.invoiceCreate').split(' (')[0]}`) }).click();
    await expect(page).toHaveURL(/\/purchasing\/invoices\/[0-9a-f-]{36}$/);

    const invoice = await call<{ lines: { description: string }[] }>(api, 'GET', `/purchasing/invoices/${page.url().split('/').pop()}`);
    expect(invoice.lines).toHaveLength(2);
  });

  test('quote to paid invoice: convert, confirm, deliver by scan, invoice, issue, collect in cash', async ({ page }) => {
    const m = messages('fr');
    const api = await login(page);
    const wh = await defaultWarehouse(api);
    const customer = await firstPartner(api, 'customers', 'Ibn Rochd');
    const variants = await Promise.all(SALE_CODES.map((code) => variantByCode(api, code)));
    // Each run brings in what it sells, so the demo stock never runs dry.
    for (const v of variants) await addStock(api, v, wh.id, shelf(wh).id, 1);

    const quote = await call<{ id: string }>(api, 'POST', '/sales/quotes', {
      customerId: customer.id, documentDate: today(), validUntil: null, notes: 'E2E sale',
      lines: variants.map((v) => ({ id: null, variantId: v.variantId, quantity: 1, unitPriceHt: 100, discountPercent: 0 })),
    });

    await page.goto(`/sales/quotes/${quote.id}`);
    await page.getByRole('button', { name: exact(m('sales.quotes.convert')) }).click();
    await page.getByRole('dialog').getByRole('button', { name: exact(m('sales.quotes.convert')) }).click();
    await expect(page).toHaveURL(/\/sales\/orders\/[0-9a-f-]{36}$/);

    await page.getByRole('button', { name: exact(m('sales.orders.confirm')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await page.getByRole('button', { name: exact(m('sales.orders.deliver')) }).click();
    await expect(page).toHaveURL(/\/sales\/deliveries\/[0-9a-f-]{36}$/);

    for (const code of SALE_CODES) {
      const picked = page.waitForResponse((r) => r.url().endsWith('/pick') && r.request().method() === 'POST');
      await scan(page, m('sales.deliveries.scanHint'), code);
      expect((await picked).ok()).toBeTruthy();
    }
    await page.getByRole('button', { name: exact(m('common.validate')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await page.getByRole('button', { name: exact(m('sales.deliveries.invoice')) }).click();
    await expect(page).toHaveURL(/\/sales\/invoices\/[0-9a-f-]{36}$/);
    const invoiceId = page.url().split('/').pop()!;

    await page.getByRole('button', { name: exact(m('sales.invoices.issue')) }).click();
    await confirmDialog(page, m('common.confirm'));
    await page.getByRole('link', { name: exact(m('sales.invoices.collect')) }).click();

    const dialog = page.getByRole('dialog');
    await dialog.getByRole('combobox').filter({ hasText: m('payments.methods.Cheque') }).click();
    await page.getByRole('option', { name: exact(m('payments.methods.Cash')) }).click();
    const saved = page.waitForResponse((r) => r.url().endsWith('/api/payments/in') && r.request().method() === 'POST');
    await dialog.getByRole('button', { name: exact(m('common.save')) }).click();
    expect((await saved).ok()).toBeTruthy();

    const invoice = await call<{ status: string; balance: number }>(api, 'GET', `/sales/invoices/${invoiceId}`);
    expect(invoice).toMatchObject({ status: 'Paid', balance: 0 });
  });

  test('counter sale: open the register, scan, cash with change, close the register', async ({ page, request }) => {
    const m = messages('fr');
    const api = await login(page, 'caisse@demo.ma');
    // Stock is brought in by an administrator: the cashier has no adjustment right.
    const admin = await apiLogin(request);
    type Register = { id: string; code: string; warehouseId: string; isActive: boolean; openSessionId: string | null };
    const registers = (await call<Register[]>(api, 'GET', '/cash/registers')).filter((r) => r.isActive);
    // The counter shows the register with an open session, else the first one.
    const register = registers.find((r) => r.openSessionId) ?? registers[0]!;
    const wh = await warehouse(api, register.warehouseId);
    const variants = await Promise.all(POS_CODES.map((code) => variantByCode(api, code)));
    for (const v of variants) await addStock(admin, v, wh.id, shelf(wh).id, 1);
    const serialItem = await variantBySku(api, SERIAL_SKU);
    const serial = serialItem.barcode ? unique('SN-E2E-') : null;
    if (serial) await addStock(admin, serialItem, wh.id, shelf(wh).id, 1, [serial]);

    // Closed after the test whatever happens (own hook timeout): the dev database is left without an open session.
    cashSession = { api, id: register.openSessionId };
    await page.goto('/cash/pos');
    if (!cashSession.id) {
      await page.getByRole('button', { name: exact(m('cash.registers.openSession')) }).click();
      await page.locator('#opening-float').fill('200');
      const opened = page.waitForResponse((r) => r.url().endsWith('/api/cash/sessions') && r.request().method() === 'POST');
      await page.getByRole('dialog').getByRole('button', { name: exact(m('cash.registers.openSession')) }).click();
      const response = await opened;
      expect(response.ok()).toBeTruthy();
      cashSession.id = ((await response.json()) as { id: string }).id;
    }

    for (const code of POS_CODES) await scan(page, m('pos.searchHint'), code);
    if (serial) {
      await scan(page, m('pos.searchHint'), gs1({ ean: serialItem.barcode!, serial }));
      await expect(page.getByRole('list', { name: m('pos.serials') }).getByText(serial)).toBeVisible();
    }

    // The button also shows its keyboard shortcut ("Payer F9").
    await page.getByRole('button', { name: new RegExp(`^\\s*${m('pos.actions.pay')}`) }).click();
    const pay = page.getByRole('dialog', { name: m('pos.pay.title') });
    await pay.getByRole('textbox', { name: exact(m('pos.pay.amount')) }).fill('20000');
    await pay.getByRole('button', { name: exact(m('payments.methods.Cash')) }).click();
    const sold = page.waitForResponse((r) => r.url().endsWith('/api/cash/pos') && r.request().method() === 'POST');
    await pay.getByRole('button', { name: new RegExp(`^\\s*${m('pos.pay.validate')}`) }).click();
    const response = await sold;
    expect(response.ok(), await response.text()).toBeTruthy();
    const receipt = (await response.json()) as { invoiceNumber: string; totalTtc: number; stampDuty: number; change: number };
    // The stamp duty is added to the change computation only when the customer bears it (tenant setting).
    expect([20000 - receipt.totalTtc, 20000 - receipt.totalTtc - receipt.stampDuty].some((c) => Math.abs(c - receipt.change) < 0.005)).toBeTruthy();

    const dialog = page.getByRole('dialog', { name: m('pos.pay.done') });
    await expect(dialog).toBeVisible();
    await expect(dialog.getByText(receipt.invoiceNumber)).toBeVisible();
    await expect(dialog.getByText(m('pos.pay.change'))).toBeVisible();
  });

  test('two payments in a row: the second dialog shows the balances left by the first, without reloading', async ({ page }) => {
    const m = messages('fr');
    const api = await login(page);
    // A customer of its own, so that its only open invoices are the two below (oldest first is then predictable).
    const customer = await call<{ id: string; name: string }>(api, 'POST', '/partners/customers', {
      name: unique('E2E Paiements '), type: 'Clinic', isActive: true, creditLimit: 0, contacts: [], addresses: [],
    });
    const variant = await variantByCode(api, SALE_CODES[0]!);
    const issue = async (price: number) => {
      const draft = await call<{ id: string }>(api, 'POST', '/sales/invoices', {
        customerId: customer.id, documentDate: today(), lines: [{ variantId: variant.variantId, quantity: 1, unitPriceHt: price, discountPercent: 0 }],
      });
      return call<{ id: string; number: string; totalTtc: number }>(api, 'POST', `/sales/invoices/${draft.id}/issue`);
    };
    const older = await issue(100);
    const newer = await issue(200);
    const left = 10;

    const receive = async (value: number, reference: string) => {
      await page.getByRole('main').getByRole('button', { name: exact(m('payments.newIn')) }).click();
      const box = page.getByRole('dialog');
      await pickRemote(page, labelled(box, m('payments.customer')), customer.name);
      // The amount is allocated on blur from the open invoices: wait until they are listed.
      await expect(box.getByRole('row').filter({ hasText: older.number })).toBeVisible();
      await box.locator('#pay-ref').fill(reference);
      const field = box.locator('#pay-amount');
      await field.fill(String(value));
      await field.press('Tab');
      return box;
    };
    const allocationOf = (box: Locator, number: string) =>
      box.getByRole('row').filter({ hasText: number }).getByRole('textbox', { name: exact(m('payments.allocated')) });
    const save = async (box: Locator) => {
      const saved = page.waitForResponse((r) => r.url().endsWith('/api/payments/in') && r.request().method() === 'POST');
      await box.getByRole('button', { name: exact(m('common.save')) }).click();
      const response = await saved;
      expect(response.ok(), await response.text()).toBeTruthy();
      const detail = page.getByRole('dialog');
      await expect(detail.getByText(m('payments.allocations'), { exact: true })).toBeVisible();
      await detail.getByRole('button', { name: exact(m('common.close')) }).first().click();
      await expect(detail).toBeHidden();
    };

    await page.goto('/cash/payments');
    const first = await receive(older.totalTtc - left, unique('CHQ-'));
    await expect(allocationOf(first, older.number)).toHaveValue(String(older.totalTtc - left));
    await save(first);

    // Same page, no reload: the older invoice must now show only what the first payment left on it.
    const second = await receive(left + newer.totalTtc, unique('CHQ-'));
    await expect(second.getByRole('row').filter({ hasText: older.number })).toContainText(amount(left));
    await expect(allocationOf(second, older.number)).toHaveValue(String(left));
    await expect(allocationOf(second, newer.number)).toHaveValue(String(newer.totalTtc));
    await save(second);

    for (const invoice of [older, newer]) {
      expect(await call<{ balance: number }>(api, 'GET', `/sales/invoices/${invoice.id}`)).toMatchObject({ balance: 0 });
    }
  });
});

test.describe('forms (fr)', () => {
  test.beforeEach(({}, info) => test.skip(info.project.name !== 'fr', 'Behaviour test: French run only.'));

  test('company profile: what is typed before the record arrives is kept', async ({ page }) => {
    const m = messages('fr');
    await login(page);
    // Slow the profile down so the user types first, as on a cold server right after a deployment.
    await page.route('**/api/settings/company', async (route) => {
      if (route.request().method() === 'GET') await new Promise((done) => setTimeout(done, 3_000));
      await route.continue();
    });
    const loaded = page.waitForResponse((r) => r.url().endsWith('/api/settings/company') && r.request().method() === 'GET');
    await page.goto('/settings/company');
    const legalName = page.getByRole('main').getByLabel(new RegExp(`^\\s*${m('settings.company.legalName')}\\s*\\*?\\s*$`));
    await legalName.fill('Saisie en cours SARL');
    await loaded;
    await expect(legalName).toHaveValue('Saisie en cours SARL');
  });
});

test.describe('read-only screens', () => {
  test('dashboard shows its KPI cards and a customer statement loads', async ({ page }, info) => {
    const locale = localeOf(info);
    const m = messages(locale);
    const api = await login(page);

    await page.goto(`/${locale}/dashboard`);
    await expect(page.locator('main h1')).toHaveText(m('dashboard.title'));
    for (const kpi of ['today', 'month', 'year']) await expect(page.getByText(m(`dashboard.kpi.${kpi}`), { exact: true })).toBeVisible();

    const customer = await firstPartner(api, 'customers', 'Ibn Rochd');
    await page.goto(`/${locale}/partners/customers/${customer.id}/statement`);
    await expect(page.locator('main h1')).toHaveText(m('partners.statement.title'));
    await expect(page.getByText(customer.code).first()).toBeVisible();
    await expect(page.getByRole('columnheader', { name: m('partners.statement.debit') })).toBeVisible();
  });
});
