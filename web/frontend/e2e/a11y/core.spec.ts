import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';

test.describe('accessibility of the core screens @w1n', () => {
  for (const name of ['pre-launch', 'live', 'errors', 'network-down'] as const) {
    test(`home page in the ${name} scenario`, async ({ page, scenario }) => {
      await scenario(name);
      // At rest: a section that is half revealed would be judged for its contrast.
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await page.goto('/', { waitUntil: 'networkidle' });

      await expectNoA11yViolations(page);
    });
  }

  test('scenario panel, open', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });
    await page.getByRole('button', { name: 'Escenarios' }).click();

    await expectNoA11yViolations(page);
  });

  test('design kit', async ({ page }) => {
    await page.goto('/_kit', { waitUntil: 'networkidle' });
    await expect(page.getByText('--mu-color-bg-page')).toBeVisible();

    await expectNoA11yViolations(page);
  });

  test('missing page', async ({ page }) => {
    await page.goto('/no-existe', { waitUntil: 'networkidle' });

    await expectNoA11yViolations(page);
  });
});
