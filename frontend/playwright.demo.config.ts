import { defineConfig, devices } from '@playwright/test';

// Recorded functional demo, one video per module, against the recette tenant "Démo Guide".
// Modules build on each other (products before prices, prices before customers...), so everything runs in order
// on one worker and nothing is retried: a retry would replay a half-done module on data that already exists.
// slowMo keeps the videos watchable; the timeouts are generous because of it.
const size = { width: 1440, height: 900 };

export default defineConfig({
  testDir: './e2e/demo',
  outputDir: '../_demos/.runs',
  workers: 1,
  fullyParallel: false,
  retries: 0,
  timeout: 30 * 60_000,
  expect: { timeout: 30_000 },
  reporter: [['list']],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'https://medical.nocido.com',
    headless: true,
    locale: 'fr-FR',
    viewport: size,
    video: { mode: 'on', size },
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
    actionTimeout: 60_000,
    navigationTimeout: 90_000,
    launchOptions: { slowMo: Number(process.env.DEMO_SLOWMO ?? 400) },
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'], locale: 'fr-FR', viewport: size } }],
});
