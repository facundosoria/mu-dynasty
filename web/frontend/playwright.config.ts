import { defineConfig, devices } from '@playwright/test';
import { API_ORIGIN, APP_PORT, APP_URL, MOCK_PORT, MOCK_URL } from './e2e/fixtures/servers';

const PHONE = { width: 390, height: 844 };
const isCi = Boolean(process.env['CI']);

export default defineConfig({
  testDir: 'e2e',
  fullyParallel: true,
  forbidOnly: isCi,
  retries: isCi ? 1 : 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  snapshotPathTemplate: '{testDir}/visual/__screenshots__/{projectName}/{testFilePath}/{arg}{ext}',
  expect: { toHaveScreenshot: { maxDiffPixelRatio: 0.001 } },
  use: { baseURL: APP_URL, locale: 'es-AR', trace: 'retain-on-failure' },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] } },
    { name: 'webkit', use: { ...devices['Desktop Safari'] } },
    { name: 'mobile-chrome', use: { ...devices['Pixel 7'], viewport: PHONE } },
    { name: 'mobile-safari', use: { ...devices['iPhone 13'], viewport: PHONE } },
  ],
  // Never reuses a running server: a stale build would be tested without notice.
  webServer: [
    {
      // The mocks import generated code, which a clean checkout does not have yet.
      command: 'npm run generate && npm run mock',
      url: `${MOCK_URL}/healthz`,
      env: { MU_MOCK_PORT: MOCK_PORT },
      reuseExistingServer: false,
      timeout: 240_000,
    },
    {
      command: 'npm run build:mock && npm run serve:ssr',
      url: APP_URL,
      env: {
        PORT: APP_PORT,
        MU_API_ORIGIN: API_ORIGIN,
        MU_SITE_ORIGIN: process.env['MU_SITE_ORIGIN'] ?? APP_URL,
        // Leaves Angular's persistent cache off: on Windows the build crashes now and then
        // with it on, and here it saves no time.
        CI: 'true',
      },
      reuseExistingServer: false,
      timeout: 240_000,
    },
  ],
});
