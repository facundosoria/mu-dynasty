import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';

test.describe('accessibility of the motion kit @w2b', () => {
  for (const reducedMotion of ['no-preference', 'reduce'] as const) {
    test(`motion section with motion: ${reducedMotion}`, async ({ page }) => {
      await page.emulateMedia({ reducedMotion });
      await page.goto('/_kit', { waitUntil: 'networkidle' });
      await expect(page.getByRole('heading', { level: 2, name: 'Movimiento' })).toBeVisible();
      // A block that is still entering is half transparent; at the end of the page all are in.
      await page.evaluate('scrollTo(0, document.documentElement.scrollHeight)');

      await expectNoA11yViolations(page);
    });
  }
});
