import type { Page } from '@playwright/test';
import { expectNoCspViolations, watchCspViolations } from '../fixtures/csp';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE, watchLayoutShift } from '../fixtures/shell';

const NOTICE = { name: 'Aviso del sitio' };
const MAX_SHIFT = 0.02;

async function settle(page: Page): Promise<void> {
  await page.waitForLoadState('networkidle');
  await page.evaluate('document.fonts.ready.then(() => true)');
}

async function closeNotice(page: Page): Promise<void> {
  await page.goto('/ranking', { waitUntil: 'networkidle' });
  await page.getByRole('complementary', NOTICE).getByRole('button').click();
  await expect(page.getByRole('complementary', NOTICE)).toHaveCount(0);
}

test.describe('first paint with the notice @w2y', () => {
  test.skip(({ browserName }) => browserName !== 'chromium', 'Only Chromium reports shifts');
  test.beforeEach(async ({ scenario }) => {
    await scenario('pre-launch');
  });

  for (const viewport of [PHONE, DESKTOP]) {
    const width = `${String(viewport.width)} px`;

    for (const closed of [false, true]) {
      test(`reloads without moving with the notice ${closed ? 'closed' : 'open'} at ${width}`, async ({
        page,
      }) => {
        await page.setViewportSize(viewport);
        const violations = await watchCspViolations(page);
        if (closed) await closeNotice(page);
        const shift = await watchLayoutShift(page);

        for (const path of ['/', '/ranking', '/ranking']) {
          await page.goto(path);
          await settle(page);
          await expect(page.getByRole('complementary', NOTICE)).toHaveCount(closed ? 0 : 1);
          expect(await shift(), path).toBeLessThan(MAX_SHIFT);
        }

        expect(violations).toEqual([]);
        await expectNoCspViolations(page);
      });
    }
  }

  test('hides the closed notice before the application runs', async ({ page }) => {
    await closeNotice(page);
    // Without the application the page stays as the server drew it.
    await page.route(/\/main-[\w-]+\.js$/, (route) => route.abort());

    await page.goto('/ranking');

    const bar = page.locator('mu-announcement-bar [data-notice]');
    await expect(bar).toHaveCount(1);
    await expect(bar).toBeHidden();
  });

  test('draws a notice other than the closed one', async ({ page }) => {
    await page.addInitScript(
      `localStorage.setItem('mu:preferences', '{"dismissedAnnouncementId":"an-older-one"}')`,
    );
    await page.route(/\/main-[\w-]+\.js$/, (route) => route.abort());

    await page.goto('/ranking');

    await expect(page.getByRole('complementary', NOTICE)).toBeVisible();
  });
});
