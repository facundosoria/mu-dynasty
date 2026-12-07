import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';

test.describe('accessibility of the design kit @w2a', () => {
  for (const width of [390, 1440]) {
    test(`has no violations at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      // Still, so that nothing is measured halfway through a movement.
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await page.goto('/_kit', { waitUntil: 'networkidle' });
      await expect(page.locator('#primitives mu-zoned-time').first()).toContainText('en tu zona');

      await expectNoA11yViolations(page);
    });
  }

  for (const state of ['loading', 'empty', 'error', 'offline']) {
    test(`has no violations while a view is ${state}`, async ({ page }) => {
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await page.goto('/_kit', { waitUntil: 'networkidle' });

      await page.locator('#demo-async').getByRole('button', { name: state }).click();

      await expectNoA11yViolations(page);
    });
  }
});
