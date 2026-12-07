import { expect, test } from '../fixtures/scenario';
import { openWikiScreen } from '../fixtures/wiki';
import { expectReference, withoutItemIcons } from './reference';

/**
 * What is compared of each screen. The catalog and the ancient sets are narrowed: whole they
 * are pictures of tens of thousands of pixels.
 */
const SCREENS = [
  { name: 'wiki-catalog', path: '/wiki?q=dragon+armor', part: 'mu-catalog-view' },
  { name: 'wiki-weapon', path: '/wiki/items/katache-0-3?nivel=15&exc=true', part: 'mu-item-view' },
  { name: 'wiki-comparator', path: '/wiki/sets', part: 'mu-set-view' },
  { name: 'wiki-ancient', path: '/wiki/ancient', part: 'mu-ancient-view .sets > li:first-child' },
  { name: 'wiki-refinement', path: '/wiki/refinamiento', part: 'mu-refinement-view' },
] as const;

const TALL = 3200;

/** The screens of the wiki at the two widths of reference. */
test.describe('screens of the wiki @w5b', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });
  test.beforeEach(({ page }) => withoutItemIcons(page));

  for (const { name, path, part } of SCREENS) {
    for (const width of [390, 1440]) {
      test(`${name} at ${String(width)} px`, async ({ page }) => {
        // Tall enough for the part to fit without scrolling: otherwise the sticky header and
        // what is fixed to the bottom land in the middle of the picture, over its content.
        await page.setViewportSize({ width, height: TALL });
        await openWikiScreen(page, path);
        const target = page.locator(part);
        await expect(target).toBeVisible();

        await expectReference(target, `${name}-${String(width)}.png`);
      });
    }
  }
});
