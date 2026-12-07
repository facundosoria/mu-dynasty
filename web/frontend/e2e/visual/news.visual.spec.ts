import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

async function openListing(page: Page): Promise<void> {
  await page.goto('/noticias', { waitUntil: 'networkidle' });
  await expect(page.getByRole('main').locator('mu-news-card')).toHaveCount(8);
}

async function openNote(page: Page): Promise<void> {
  await page.goto('/noticias/como-se-refina-en-mu-dynasty', { waitUntil: 'networkidle' });
  // The related notes only load once they have been near the screen.
  await page.getByRole('link', { name: 'Volver a noticias' }).scrollIntoViewIfNeeded();
  await expect(page.getByRole('heading', { name: 'Notas relacionadas' })).toBeVisible();
}

/** What stays on the screen while it scrolls, and would be drawn over a taller capture. */
const PINNED = 'mu-header, mu-bottom-bar';

const SCREENS = [
  ['news-list', openListing],
  ['news-article', openNote],
] as const;

test.describe('news screens @w4b', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const [name, open] of SCREENS) {
    for (const width of [390, 1440]) {
      test(`${name} matches its reference at ${String(width)} px`, async ({ page }) => {
        await page.setViewportSize({ width, height: 900 });
        await open(page);

        await page.locator(PINNED).evaluateAll((nodes) => {
          for (const node of nodes) node.remove();
        });

        // The content of the page alone: the shell has references of its own.
        await expectReference(page.getByRole('main'), `${name}-${String(width)}.png`);
      });
    }
  }
});
