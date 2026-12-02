import { defineConfig, devices } from '@playwright/test';

// Smoke tests against a running stack (pnpm dev + API). Arabic runs as its own project to cover RTL.
export default defineConfig({
  testDir: './e2e',
  timeout: 30_000,
  use: { baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:3000', trace: 'retain-on-failure' },
  projects: [
    { name: 'fr', use: { ...devices['Desktop Chrome'], locale: 'fr-FR' } },
    { name: 'ar', use: { ...devices['Desktop Chrome'], locale: 'ar-MA' } },
  ],
});
