/// <reference lib="dom" />
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

/** The primitives of `/_kit` at the two widths of reference. */
test.describe('primitives of the design kit @w2a', () => {
  // The kit shows an instant in the zone of the player as well, so the zone is part of it.
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const width of [390, 1440]) {
    test(`at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.goto('/_kit', { waitUntil: 'networkidle' });
      const primitives = page.locator('#primitives');
      await expect(primitives.locator('mu-zoned-time').first()).toContainText('en tu zona');

      const box = await primitives.boundingBox();
      expect(box?.width).toBeLessThanOrEqual(width);

      await expectReference(primitives, `primitives-${String(width)}.png`);
    });
  }
});
