import { defineConfig, devices } from '@playwright/test';

// End-to-end acceptance scenario (docs/recette/SCENARIO.md) against the recette tenant "Démo Guide".
// Modules build on each other (products before prices, prices before customers...), so everything runs in order
// on one worker and nothing is retried: a retry would replay a half-done module on data that already exists.
// Recording is opt-in (DEMO_VIDEO=1, DEMO_SLOWMO=400 for watchable videos); the default run is a fast headless check.
const size = { width: 1440, height: 900 };

export default defineConfig({
  testDir: './e2e/demo',
  outputDir: process.env.DEMO_VIDEO ? '../_demos/.runs' : './test-results/demo',
  workers: 1,
  fullyParallel: false,
  retries: 0,
  timeout: 30 * 60_000,
  expect: { timeout: 30_000 },
  reporter: [['list']],
  use: {
    // « Démo Guide » is internal only (refused on altima.ma): SSH tunnel to the web container, see docs/DEPLOY.md.
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:14133',
    headless: true,
    locale: 'fr-FR',
    viewport: size,
    video: process.env.DEMO_VIDEO ? { mode: 'on', size } : 'off',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
    actionTimeout: 60_000,
    navigationTimeout: 90_000,
    launchOptions: { slowMo: Number(process.env.DEMO_SLOWMO ?? 0) },
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'], locale: 'fr-FR', viewport: size } }],
});
