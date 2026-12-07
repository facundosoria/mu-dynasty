import { expectNoCspViolations, watchCspViolations } from '../fixtures/csp';
import { liveToast, openControls } from '../fixtures/kit';
import { expect, test } from '../fixtures/scenario';

/** The parts of `shared/ui` that write to the page only once somebody uses them. */
test.describe('design kit under the policy @w1c', () => {
  test('shows toasts, dialogs, drawers and icons without breaking it', async ({ page }) => {
    const violations = await watchCspViolations(page);
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    const section = await openControls(page);
    const press = (name: string) => section.getByRole('button', { name, exact: true }).click();

    await expect(page.locator('mu-icon svg').first()).toBeAttached();

    for (const tone of ['informativo', 'de éxito', 'de error']) {
      await press(`Aviso ${tone}`);
    }
    for (let shown = 0; shown < 3; shown++) {
      await liveToast(page).getByRole('button').click();
    }

    // Inside a modal the toast is also announced by the CDK.
    await press('Abrir cajón');
    const drawer = page.getByRole('dialog', { name: 'Menú de ejemplo' });
    await drawer.getByRole('button', { name: 'Avisar desde el cajón' }).click();
    await expect(page.locator('.cdk-live-announcer-element')).not.toBeEmpty();
    await drawer.getByRole('button', { name: 'Listo' }).click();
    await expect(drawer).toBeHidden();

    await press('Abrir cajón a la izquierda');
    await expect(page.getByRole('dialog', { name: 'Cajón izquierdo' })).toBeVisible();
    await page.keyboard.press('Escape');

    await press('Abrir diálogo');
    const dialog = page.getByRole('dialog', { name: 'Confirmar la acción' });
    await dialog.getByRole('button', { name: 'Aceptar' }).click();
    await expect(dialog).toBeHidden();

    await press('Copiar dirección');
    await section.getByRole('tab', { name: 'Resets' }).click();
    await section.locator('summary').first().click();
    // Whatever waits for the viewport.
    await page.keyboard.press('End');
    await page.waitForLoadState('networkidle');

    expect(errors).toEqual([]);
    expect(violations).toEqual([]);
    await expectNoCspViolations(page);
  });
});
