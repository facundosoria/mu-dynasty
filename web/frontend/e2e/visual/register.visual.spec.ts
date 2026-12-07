import type { Locator, Page } from '@playwright/test';
import { fakeTurnstile, fillRegister, openRegister, ownAccountSession } from '../fixtures/register';
import { expect, test } from '../fixtures/scenario';
import { expectReference } from './reference';

/** What stays on the screen while it scrolls, and would be drawn over a taller capture. */
const PINNED = 'mu-header, mu-bottom-bar';

/** The `<main>` of the page without what the frame pins over it. */
async function content(page: Page): Promise<Locator> {
  await page.locator(PINNED).evaluateAll((nodes) => {
    for (const node of nodes) node.remove();
  });
  return page.getByRole('main');
}

/**
 * The registration at the two widths of reference. The widget of Turnstile is masked by the
 * double of the suite, which keeps its space and draws nothing.
 */
test.describe('registration @w4f', () => {
  test.use({ timezoneId: 'UTC', contextOptions: { reducedMotion: 'reduce' } });

  test.beforeEach(async ({ page }) => {
    await ownAccountSession(page);
    await fakeTurnstile(page);
  });

  for (const width of [390, 1440]) {
    test(`empty form at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await openRegister(page);

      await expectReference(await content(page), `register-empty-${String(width)}.png`);
    });

    test(`form with errors at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      const screen = await openRegister(page);
      await screen.submit.click();
      await expect(page.getByText('Escribí tu email.')).toBeVisible();
      await screen.loginName.blur();

      await expectReference(await content(page), `register-errors-${String(width)}.png`);
    });

    test(`success at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      const screen = await openRegister(page);
      await fillRegister(screen);
      await screen.submit.click();
      const welcome = page.getByRole('heading', { level: 1, name: '¡Listo, korven01!' });
      await expect(welcome).toBeFocused();
      await welcome.blur();

      await expectReference(await content(page), `register-success-${String(width)}.png`);
    });
  }
});
