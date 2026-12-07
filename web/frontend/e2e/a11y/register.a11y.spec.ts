import { expectNoA11yViolations } from '../fixtures/axe';
import { fakeTurnstile, fillRegister, openRegister, ownAccountSession } from '../fixtures/register';
import { expect, test } from '../fixtures/scenario';

test.describe('accessibility of the registration @w4f', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  test.beforeEach(async ({ page }) => {
    await ownAccountSession(page);
    await fakeTurnstile(page);
  });

  test('empty form', async ({ page }) => {
    await openRegister(page);

    await expectNoA11yViolations(page);
  });

  test('form with errors', async ({ page }) => {
    const screen = await openRegister(page);

    await screen.submit.click();
    await expect(page.getByText('Escribí tu email.')).toBeVisible();

    await expectNoA11yViolations(page);
  });

  test('taken name with suggestions, and the strength meter', async ({ page }) => {
    const screen = await openRegister(page);
    await fillRegister(screen, { loginName: 'admin' });

    await screen.submit.click();
    await expect(page.getByRole('list', { name: 'Usuarios sugeridos' })).toBeVisible();

    await expectNoA11yViolations(page);
  });

  test('general notice', async ({ page, scenario }) => {
    const screen = await openRegister(page);
    await fillRegister(screen);
    await scenario('errors');

    await screen.submit.click();
    await expect(page.getByRole('alert').filter({ hasText: 'No pudimos' })).toBeVisible();

    await expectNoA11yViolations(page);
  });

  test('success', async ({ page }) => {
    const screen = await openRegister(page);
    await fillRegister(screen);

    await screen.submit.click();
    await expect(page.getByRole('heading', { level: 1, name: '¡Listo, korven01!' })).toBeVisible();

    await expectNoA11yViolations(page);
  });

  for (const name of ['registration-closed', 'errors', 'turnstile-fails'] as const) {
    test(`page in the ${name} scenario`, async ({ page, scenario }) => {
      await scenario(name);

      await page.goto('/registro', { waitUntil: 'networkidle' });

      await expectNoA11yViolations(page);
    });
  }
});
