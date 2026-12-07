import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/scenario';
import { openPalette, palette, results, searchFor, visit } from '../fixtures/search';
import { expectReference, withoutItemIcons } from './reference';

const STATES = [
  ['search-empty', async (page: Page) => expect(results(page)).toHaveCount(4)],
  ['search-results', (page: Page) => searchFor(page, 'dragon')],
  ['search-nothing', (page: Page) => searchFor(page, 'zzzzqqqq')],
] as const;

test.describe('search palette @w6', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const [name, reach] of STATES) {
    for (const width of [390, 1440]) {
      test(`${name} matches its reference at ${String(width)} px`, async ({ page }) => {
        await withoutItemIcons(page);
        await page.setViewportSize({ width, height: 900 });
        await visit(page);
        await openPalette(page);
        await reach(page);

        await expectReference(palette(page), `${name}-${String(width)}.png`);
      });
    }
  }
});
