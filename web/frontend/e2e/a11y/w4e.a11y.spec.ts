import type { Page } from '@playwright/test';
import type { ScenarioName } from '../../mocks/scenario';
import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';

const CASES: readonly { path: string; title: string; scenarios: readonly ScenarioName[] }[] = [
  { path: '/descargas', title: 'Descargas', scenarios: ['pre-launch', 'launcher', 'errors'] },
  { path: '/acceder', title: 'Acceder', scenarios: ['pre-launch'] },
];

/** Opens every folded answer, so that axe sees what is inside. */
async function unfold(page: Page): Promise<void> {
  // Written as text: the end to end sources are type checked without the DOM.
  await page.evaluate(`document.querySelectorAll('main details:not([name])').forEach((d) => {
    d.open = true;
  })`);
}

async function check(page: Page, path: string, title: string): Promise<void> {
  await page.goto(path, { waitUntil: 'networkidle' });
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(title);
  await unfold(page);
  await expect(page.getByRole('main').locator('[aria-busy="true"]')).toHaveCount(0);

  await expectNoA11yViolations(page);
}

test.describe('accessibility of downloads and sign in @w4e', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  for (const size of [PHONE, DESKTOP]) {
    for (const { path, title, scenarios } of CASES) {
      for (const name of scenarios) {
        test(`${path} in ${name} at ${String(size.width)} px`, async ({ page, scenario }) => {
          await scenario(name);
          await page.setViewportSize(size);

          await check(page, path, title);
        });
      }
    }
  }

  test.describe('on a phone', () => {
    test.use({ viewport: PHONE, hasTouch: true, isMobile: true });
    test.skip(({ browserName }) => browserName === 'firefox', 'Firefox cannot emulate a phone');

    test('/descargas with the notice for phones', async ({ page }) => {
      await page.goto('/descargas', { waitUntil: 'networkidle' });
      await expect(page.getByText('El juego es para PC con Windows')).toBeVisible();

      await expectNoA11yViolations(page);
    });
  });
});
