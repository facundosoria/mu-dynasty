import { expectNoCspViolations, watchCspViolations } from '../fixtures/csp';
import { expect, test } from '../fixtures/scenario';

const SCENE = '#movimiento [muparallaxscene]';

/** The motion engine writes styles from code and changes pages inside view transitions. */
test.describe('motion engine under the policy @w2b', () => {
  test('moves, transitions and follows the pointer without breaking it', async ({
    page,
    isMobile,
  }) => {
    const violations = await watchCspViolations(page);
    const errors: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    await page.addInitScript(`window.transitions = 0;
      const start = Document.prototype.startViewTransition;
      if (start) Document.prototype.startViewTransition = function (...args) {
        window.transitions++;
        return start.apply(this, args);
      };`);
    const response = await page.goto('/_kit', { waitUntil: 'networkidle' });
    expect(response?.headers()['content-security-policy']).toContain('require-trusted-types-for');
    const scene = page.locator(SCENE);

    await page.getByRole('button', { name: 'Quitar los elementos' }).click();
    await page.getByRole('button', { name: 'Poner los elementos' }).click();
    await page.getByRole('button', { name: 'Cambiar con transición' }).click();
    await expect(page.getByText('Segundo estado')).toBeVisible();

    await scene.scrollIntoViewIfNeeded();
    if (!isMobile) {
      const box = await scene.boundingBox();
      if (!box) throw new Error('The scene is not on screen');
      // Moved again until it is heard: while a view transition runs, its picture covers the
      // page and takes the pointer.
      let side = 0.9;
      await expect(async () => {
        side = side === 0.9 ? 0.8 : 0.9;
        await page.mouse.move(box.x + box.width * side, box.y + box.height * side);
        expect(await scene.getAttribute('style')).toContain('--px');
      }).toPass();
      await page.mouse.move(0, 0);
    }
    // The reveals, the paused scenes and the state animation of "back to top".
    await page.evaluate('scrollTo(0, document.documentElement.scrollHeight)');
    await expect(scene).toHaveAttribute('data-ambient', 'paused');
    const choice = page.getByRole('checkbox', { name: 'Reducir animaciones' });
    await choice.check();
    await choice.uncheck();
    await page.getByRole('button', { name: 'Volver a contar' }).click();

    await page.getByRole('link', { name: 'Ir al ranking con transición de página' }).click();
    await expect(page).toHaveURL(/\/ranking$/);
    await expect(page.locator('#movimiento')).toHaveCount(0);
    await page.waitForLoadState('networkidle');

    expect(await page.evaluate('window.transitions')).toBeGreaterThanOrEqual(2);
    expect(errors).toEqual([]);
    expect(violations).toEqual([]);
    await expectNoCspViolations(page);
  });
});
