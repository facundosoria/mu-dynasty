import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';

test.describe('accessibility of the home page @w4a', () => {
  for (const name of ['pre-launch', 'pre-launch-confirmed', 'live', 'live-offline'] as const) {
    for (const viewport of [PHONE, DESKTOP]) {
      test(`has no violations at ${String(viewport.width)} px (${name})`, async ({
        page,
        scenario,
      }) => {
        await scenario(name);
        await page.setViewportSize(viewport);
        // Still, so that no entrance is judged half way through.
        await page.emulateMedia({ reducedMotion: 'reduce' });

        await page.goto('/', { waitUntil: 'networkidle' });
        await expect(page.getByRole('heading', { name: 'Sumate a la comunidad' })).toBeAttached();

        await expectNoA11yViolations(page);
      });
    }
  }
});
