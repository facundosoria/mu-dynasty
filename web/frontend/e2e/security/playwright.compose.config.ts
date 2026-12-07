import { defineConfig, devices } from '@playwright/test';

/**
 * The security specs against a running `deploy/compose.mock.yaml`, with nginx in front:
 * `npx playwright test -c e2e/security/playwright.compose.config.ts`.
 */
process.env['MU_BEHIND_PROXY'] = '1';

export default defineConfig({
  testDir: '.',
  outputDir: '../../test-results/compose',
  // One at a time: nginx limits the requests of an address (deploy/nginx/nginx.conf).
  workers: 1,
  forbidOnly: Boolean(process.env['CI']),
  reporter: [['list']],
  use: {
    baseURL: process.env['MU_COMPOSE_URL'] ?? 'http://localhost:8080',
    locale: 'es-AR',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] } },
    { name: 'webkit', use: { ...devices['Desktop Safari'] } },
  ],
});
