import { expect, test } from '../fixtures/scenario';
import { settled } from '../fixtures/settled';
import { DRAGON_ARMOR, openWikiScreen } from '../fixtures/wiki';

/** What a screen writes in its address leaves the reader where they were. */
test.describe('state in the address @w5b', () => {
  test('keeps the scroll of the page when a parameter is written', async ({ page }) => {
    await openWikiScreen(page, DRAGON_ARMOR);
    const row = page
      .getByRole('region', { name: 'Tabla de niveles' })
      .getByRole('button', { name: '+9' });
    // Focused before measuring: WebKit scrolls to what receives the focus.
    await row.focus();
    const before = await page.evaluate<number>('scrollY');
    expect(before).toBeGreaterThan(0);

    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/nivel=9/);
    // The router scrolls a moment after a navigation ends.
    await settled(page);

    expect(await page.evaluate<number>('scrollY')).toBe(before);
  });
});
