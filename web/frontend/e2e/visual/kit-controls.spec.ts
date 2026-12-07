import { openControls } from '../fixtures/kit';
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

test.describe('controls in the design kit @w2d', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const width of [390, 1440]) {
    test(`has no horizontal scroll at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await openControls(page);

      expect(await page.evaluate('document.documentElement.scrollWidth')).toBe(width);
    });

    test(`matches its reference at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      const section = await openControls(page);

      await expectReference(section, `kit-controls-${String(width)}.png`);
    });
  }
});
