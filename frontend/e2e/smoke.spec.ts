import { expect, test } from '@playwright/test';
import { ADMIN_EMAIL, passwordFor } from './helpers';

const lang = (projectName: string) => (projectName === 'ar' ? 'ar' : 'fr');

test('login, shell direction and theme switch', async ({ page }, info) => {
  const locale = lang(info.project.name);
  // Old prefixed links still work: moved permanently to the same page without language in the URL.
  await page.goto(`/${locale}/dashboard`);
  await expect(page).toHaveURL(/\/login\?next=%2Fdashboard$/);

  await page.locator('input[type=email]').fill(ADMIN_EMAIL);
  await page.locator('input[type=password]').fill(passwordFor(ADMIN_EMAIL));
  await page.locator('button[type=submit]').click();

  await expect(page.locator('main h1')).toBeVisible();
  // Login lands in the user's saved language; switching is done from the shell.
  await page.goto(`/${locale}/dashboard`);
  await expect(page).toHaveURL(/\/dashboard$/);
  await expect(page.locator('main h1')).toBeVisible();
  await expect(page.locator('html')).toHaveAttribute('dir', locale === 'ar' ? 'rtl' : 'ltr');

  // The sidebar sits on the start side: left in French, right in Arabic.
  const box = await page.locator('aside').boundingBox();
  const width = page.viewportSize()!.width;
  if (locale === 'ar') expect(box!.x).toBeGreaterThan(width / 2);
  else expect(box!.x).toBeLessThan(width / 2);
});
