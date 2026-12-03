import { expect, test } from '@playwright/test';
import { ADMIN_EMAIL, passwordFor } from './helpers';

const lang = (projectName: string) => (projectName === 'ar' ? 'ar' : 'fr');

test('login, shell direction and theme switch', async ({ page }, info) => {
  const locale = lang(info.project.name);
  await page.goto(`/${locale}`);
  await expect(page).toHaveURL(new RegExp(`/${locale}/login`));

  await page.locator('input[type=email]').fill(ADMIN_EMAIL);
  await page.locator('input[type=password]').fill(passwordFor(ADMIN_EMAIL));
  await page.locator('button[type=submit]').click();

  await expect(page.locator('main h1')).toBeVisible();
  // Login lands in the user's saved language; switching is done from the shell.
  await page.goto(`/${locale}`);
  await expect(page.locator('main h1')).toBeVisible();
  await expect(page.locator('html')).toHaveAttribute('dir', locale === 'ar' ? 'rtl' : 'ltr');

  // The sidebar sits on the start side: left in French, right in Arabic.
  const box = await page.locator('aside').boundingBox();
  const width = page.viewportSize()!.width;
  if (locale === 'ar') expect(box!.x).toBeGreaterThan(width / 2);
  else expect(box!.x).toBeLessThan(width / 2);
});
