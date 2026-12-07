import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';

test.describe('accessibility of the frame of the site @w2c', () => {
  for (const viewport of [PHONE, DESKTOP]) {
    const width = String(viewport.width);

    for (const name of ['pre-launch', 'live', 'maintenance', 'errors'] as const) {
      test(`home page in ${name} at ${width} px`, async ({ page, scenario }) => {
        await page.setViewportSize(viewport);
        await scenario(name);
        // At rest: a section that is half revealed would be judged for its contrast.
        await page.emulateMedia({ reducedMotion: 'reduce' });
        await page.goto('/', { waitUntil: 'networkidle' });

        await expectNoA11yViolations(page);
      });
    }

    test(`missing page at ${width} px`, async ({ page }) => {
      await page.setViewportSize(viewport);
      await page.goto('/no-existe', { waitUntil: 'networkidle' });

      await expectNoA11yViolations(page);
    });
  }

  for (const path of ['/', '/no-existe']) {
    test(`drawer open over ${path}`, async ({ page }) => {
      await page.setViewportSize(PHONE);
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await page.goto(path, { waitUntil: 'networkidle' });
      await page.getByRole('button', { name: 'Menú' }).click();
      await expect(page.getByRole('dialog', { name: 'Menú' })).toBeVisible();

      await expectNoA11yViolations(page);
    });
  }
});
