import { defineConfig, devices } from '@playwright/test';

// Smoke tests and business journeys against a running stack (pnpm dev + API). Arabic runs as its own project to cover RTL.
// Generous timeouts: in dev the pages compile on first visit and the database sits behind an SSH tunnel.
export default defineConfig({
  testDir: './e2e',
  // The recorded demo has its own config (playwright.demo.config.ts) and runs against the recette only.
  testIgnore: ['demo/**'],
  timeout: 120_000,
  expect: { timeout: 20_000 },
  use: { baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:3000', trace: 'retain-on-failure' },
  projects: [
    { name: 'fr', use: { ...devices['Desktop Chrome'], locale: 'fr-FR' } },
    { name: 'ar', use: { ...devices['Desktop Chrome'], locale: 'ar-MA' } },
  ],
});
