import type { Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { watchCspViolations, expectNoCspViolations } from '../fixtures/csp';
import { untilJustBeforeOpening } from '../fixtures/launch';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';
import { measureMotion } from '../perf/long-tasks';

const NOTICE = { name: 'Aviso del sitio' };
/** The budget of the layout shift of the site (02-frontend.md). */
const MAX_SHIFT = 0.05;
/** How long before the opening the measure starts, and how long it lasts. */
const LEAD_MS = 1500;
const WINDOW_MS = 4000;
const SIZES = [PHONE, { width: 768, height: 1024 }, DESKTOP];

const top = (page: Page) =>
  page.getByRole('banner').evaluate((header) => header.getBoundingClientRect().top);

// A trace snapshots the whole page at every action, and would be what is measured.
test.use({ trace: 'off' });

test.describe('opening of the home page on screen @w4h', () => {
  for (const viewport of SIZES) {
    for (const reducedMotion of ['no-preference', 'reduce'] as const) {
      const width = String(viewport.width);

      test(`barely moves the page at ${width} px (motion: ${reducedMotion})`, async ({
        page,
        scenario,
        browserName,
      }) => {
        test.setTimeout(60_000);
        const problems = consoleProblems(page);
        await watchCspViolations(page);
        await page.setViewportSize(viewport);
        await page.emulateMedia({ reducedMotion });
        await scenario('launch-imminent');
        await page.goto('/');
        const notice = page.getByRole('complementary', NOTICE);
        await expect(notice).toBeVisible();
        const noticeHeight = (await notice.boundingBox())?.height ?? 0;
        await untilJustBeforeOpening(page, LEAD_MS);

        // Only Chromium reports the layout shifts.
        const measure =
          browserName === 'chromium' ? await measureMotion(page, WINDOW_MS) : undefined;
        // Without a measure there is no window to sit through: the opening is waited for.
        await expect(
          page.locator('mu-hero').getByRole('link', { name: 'Crear cuenta' }),
        ).toBeVisible({ timeout: WINDOW_MS + LEAD_MS });
        await expect(notice).toHaveCount(0);
        if (measure) {
          test.info().annotations.push({
            type: 'measure',
            description: `CLS ${measure.layoutShift.toFixed(4)}`,
          });
          expect(measure.layoutShift).toBeLessThan(MAX_SHIFT);
        }
        // With motion the room of the notice is given back; without it, on the next page.
        if (reducedMotion === 'reduce') {
          expect(await top(page)).toBeCloseTo(noticeHeight, 0);
          await page.locator('mu-hero').getByRole('link', { name: 'Descargar cliente' }).click();
          await expect(page).toHaveURL(/\/descargas$/);
        }
        await expect(page.locator('mu-announcement-bar aside')).toHaveCount(0);
        await expect.poll(() => top(page)).toBe(0);
        await expect(page.locator('mu-shell[data-lifting]')).toHaveCount(0);
        expect(problems).toEqual([]);
        await expectNoCspViolations(page);
      });
    }
  }
});
