import type { Page } from '@playwright/test';
import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';

/** Opens every folded section and answer, so that axe sees what is inside. */
async function unfold(page: Page): Promise<void> {
  // Written as text: the end to end sources are type checked without the DOM.
  await page.evaluate(`document.querySelectorAll('details:not([name])').forEach((d) => {
    d.open = true;
  })`);
}

test.describe('accessibility of information and legal pages @w4d', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  for (const width of [390, 1440]) {
    for (const scenario of ['live', 'empty', 'errors'] as const) {
      test(`information in ${scenario} at ${String(width)} px`, async ({
        page,
        scenario: choose,
      }) => {
        await choose(scenario);
        await page.setViewportSize({ width, height: 900 });
        await page.goto('/informacion', { waitUntil: 'networkidle' });
        await unfold(page);
        await page.locator('#faq').scrollIntoViewIfNeeded();
        await expect(page.getByRole('main').locator('[aria-busy="true"]')).toHaveCount(0);

        await expectNoA11yViolations(page);
      });
    }

    test(`the rules at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.goto('/legal/reglas', { waitUntil: 'networkidle' });
      await unfold(page);
      await expect(page.getByRole('heading', { level: 1 })).toHaveText('Reglas del servidor');

      await expectNoA11yViolations(page);
    });
  }
});
