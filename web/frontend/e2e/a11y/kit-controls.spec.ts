import { expectNoA11yViolations } from '../fixtures/axe';
import { exampleForm, liveToast, openControls } from '../fixtures/kit';
import { expect, test } from '../fixtures/scenario';

test.describe('accessibility of the controls @w2d', () => {
  // A panel that is still fading in would be measured with the wrong contrast.
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  for (const width of [390, 1440]) {
    test(`design kit at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await openControls(page);

      await expectNoA11yViolations(page);
    });
  }

  test('form with errors', async ({ page }) => {
    await openControls(page);
    await exampleForm(page).getByRole('button', { name: 'Enviar' }).click();
    await expect(page.getByText('Elegí un mundo.').last()).toBeVisible();

    await expectNoA11yViolations(page);
  });

  for (const [button, dialog] of [
    ['Abrir cajón', 'Menú de ejemplo'],
    ['Abrir cajón a la izquierda', 'Cajón izquierdo'],
    ['Abrir diálogo', 'Confirmar la acción'],
  ] as const) {
    test(`open: ${dialog}`, async ({ page }) => {
      const section = await openControls(page);
      await section.getByRole('button', { name: button, exact: true }).click();
      await expect(page.getByRole('dialog', { name: dialog })).toBeVisible();

      await expectNoA11yViolations(page);
    });
  }

  test('toast', async ({ page }) => {
    const section = await openControls(page);
    await section.getByRole('button', { name: 'Aviso de error' }).click();
    await expect(liveToast(page)).toBeVisible();

    await expectNoA11yViolations(page);
  });
});
