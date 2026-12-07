/// <reference lib="dom" />
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

const CASES = [
  { path: '/descargas', scenario: 'pre-launch', file: 'downloads', ready: '¿Cómo cambio la' },
  { path: '/descargas', scenario: 'launcher', file: 'downloads-launcher', ready: 'Se actualiza' },
  { path: '/acceder', scenario: 'pre-launch', file: 'sign-in', ready: 'gestionar tu cuenta' },
] as const;

test.describe('downloads and sign in @w4e', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' }, timezoneId: 'UTC' });

  for (const { path, scenario: name, file, ready } of CASES) {
    for (const width of [390, 1440]) {
      test(`${path} in ${name} at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario(name);
        await page.setViewportSize({ width, height: 900 });
        await page.goto(path, { waitUntil: 'networkidle' });
        await expect(page.getByRole('main')).toContainText(ready);
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);

        // The fixed bar of the phone would cover whatever the capture finds under it.
        await page.locator('mu-bottom-bar').evaluateAll((nodes) => {
          for (const node of nodes) node.remove();
        });

        await expectReference(page.getByRole('main'), `${file}-${String(width)}.png`);
      });
    }
  }
});
