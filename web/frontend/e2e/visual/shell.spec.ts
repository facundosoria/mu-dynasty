/// <reference lib="dom" />
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE, overflowsSideways } from '../fixtures/shell';
import { expectReference } from './reference';

/** What stays on the screen while it scrolls, and would be drawn over a taller capture. */
const PINNED = 'mu-header, mu-bottom-bar';

/**
 * Opens a page before the opening, with a date still to confirm: its notice names no date
 * and counts no days, so the picture is the same every day.
 */
async function open(page: Page, path: string, width: number): Promise<void> {
  await page.setViewportSize({ width, height: 900 });
  await page.goto(path, { waitUntil: 'networkidle' });
  await expect(page.getByRole('complementary', { name: 'Aviso del sitio' })).toBeVisible();
  expect(await overflowsSideways(page)).toBe(false);
}

test.describe('frame of the site @w2c', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  for (const width of [390, 768, 1024, 1440]) {
    test(`notice, header and footer at ${String(width)} px`, async ({ page }) => {
      await open(page, '/ranking', width);
      await expectReference(page.locator('mu-announcement-bar'), `notice-${String(width)}.png`);
      await expectReference(page.locator('mu-header'), `header-${String(width)}.png`);
      if (width < 1024) {
        await expectReference(page.locator('mu-bottom-bar'), `bottom-bar-${String(width)}.png`);
      }

      await page.locator(PINNED).evaluateAll((nodes) => {
        for (const node of nodes) node.remove();
      });
      await expectReference(page.locator('mu-footer'), `footer-${String(width)}.png`);
    });
  }

  test('header of the home page, with the emblem alone', async ({ page }) => {
    await open(page, '/', DESKTOP.width);

    await expectReference(page.locator('mu-header'), 'header-home-1440.png');
  });

  test('drawer open at 390 px', async ({ page }) => {
    await open(page, '/ranking', PHONE.width);
    await page.getByRole('button', { name: 'Menú' }).click();
    const drawer = page.getByRole('dialog', { name: 'Menú' });
    await expect(drawer.getByRole('link', { name: /^Discord/ })).toBeVisible();

    await expectReference(drawer, 'drawer-390.png');
  });

  for (const width of [PHONE.width, DESKTOP.width]) {
    test(`missing page at ${String(width)} px`, async ({ page }) => {
      await open(page, '/no-existe', width);
      await page.locator(PINNED).evaluateAll((nodes) => {
        for (const node of nodes) node.remove();
      });

      await expectReference(page.getByRole('main'), `not-found-${String(width)}.png`);
    });
  }
});
