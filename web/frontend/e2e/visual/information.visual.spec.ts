/// <reference lib="dom" />
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

const PAGES = [
  { path: '/informacion', file: 'information', ready: '¿Dónde reporto un bug?' },
  { path: '/legal/privacidad', file: 'privacy', ready: 'Cómo pedir que borremos tu cuenta' },
] as const;

test.describe('information and legal pages @w4d', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' }, timezoneId: 'UTC' });

  for (const { path, file, ready } of PAGES) {
    for (const width of [390, 1440]) {
      test(`${path} at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario('live');
        await page.setViewportSize({ width, height: 900 });
        await page.goto(path, { waitUntil: 'networkidle' });
        await expect(page.getByRole('main')).toContainText(ready);
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
        // The calendar is ordered and counted from the time of the run, and what stays on the
        // screen while it scrolls would be drawn over a capture this tall: both stay out.
        await page.locator('mu-events-section, mu-header, mu-bottom-bar').evaluateAll((nodes) => {
          for (const node of nodes) node.remove();
        });

        await expectReference(page.getByRole('main'), `${file}-${String(width)}.png`);
      });
    }
  }
});
