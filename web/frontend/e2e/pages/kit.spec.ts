/// <reference lib="dom" />
import type { Locator, Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';

const FOCUSABLE = 'a[href], button:not(:disabled), input, select, textarea, [tabindex="0"]';

async function openKit(page: Page): Promise<Locator> {
  await page.goto('/_kit', { waitUntil: 'networkidle' });
  const primitives = page.locator('#primitives');
  await expect(primitives.locator('mu-button, [mu-button]').first()).toBeVisible();
  return primitives;
}

/** Whether the focused element, or the layer it draws its ring on, shows an outline. */
function hasVisibleRing(element: Element): boolean {
  return [null, '::after'].some((pseudo) => {
    const style = getComputedStyle(element, pseudo);
    const transparent = style.outlineColor === 'rgba(0, 0, 0, 0)';
    return style.outlineStyle !== 'none' && style.outlineWidth !== '0px' && !transparent;
  });
}

/** The animations of this section alone: the others of the kit have their own. */
const animationsInside = (section: Element): number =>
  section.getAnimations({ subtree: true }).length;

test.describe('design kit, primitives @w2a', () => {
  test('goes through every control in order, with a visible focus ring', async ({
    page,
    browserName,
  }) => {
    // WebKit follows Safari, which never stops on a link with these keys: there it goes
    // through the buttons.
    const webkit = browserName === 'webkit';
    const tab = webkit ? 'Alt+Tab' : 'Tab';
    const primitives = await openKit(page);
    const controls = primitives.locator(webkit ? 'button:not(:disabled)' : FOCUSABLE);
    const total = await controls.count();
    expect(total).toBeGreaterThan(30);

    await controls.first().focus();
    // Focus moved by script does not count as keyboard focus: leave and come back.
    await page.keyboard.press(`Shift+${tab}`);
    for (let index = 0; index < total; index += 1) {
      await page.keyboard.press(tab);
      const control = controls.nth(index);
      await expect(control).toBeFocused();
      expect(await control.evaluate(hasVisibleRing), `ring of control ${String(index)}`).toBe(true);
    }
  });

  test('presses buttons with Enter and Space', async ({ page }) => {
    const primitives = await openKit(page);
    const button = primitives.getByRole('button', { name: 'Ancho completo' });

    await button.press('Enter');
    await button.press('Space');

    await expect(primitives.getByText('Clics: 2')).toBeVisible();
  });

  test('toggles a filter with the keyboard', async ({ page }) => {
    const primitives = await openKit(page);
    const chip = primitives.getByRole('button', { name: 'Caballero' });

    await chip.press('Space');
    await expect(chip).toHaveAttribute('aria-pressed', 'true');
    await chip.press('Enter');

    await expect(chip).toHaveAttribute('aria-pressed', 'false');
  });

  test('does nothing on a link that is disabled', async ({ page }) => {
    const primitives = await openKit(page);

    await primitives.getByRole('link', { name: 'Enlace apagado' }).first().press('Enter');

    await expect(page).toHaveURL(/\/_kit$/);
  });

  for (const name of ['Toda la tarjeta lleva', 'la info del servidor']) {
    test(`follows «${name}» without loading the page again`, async ({ page }) => {
      const primitives = await openKit(page);
      let documents = 0;
      page.on('request', (request) => {
        if (request.resourceType() === 'document') documents += 1;
      });

      await primitives.getByRole('link', { name, exact: true }).press('Enter');

      await expect(page).toHaveURL(/\/informacion$/);
      expect(documents).toBe(0);
    });
  }

  test('covers the whole card with its link, and keeps the footer apart', async ({ page }) => {
    const primitives = await openKit(page);
    const card = primitives.locator('mu-card.is-linked');

    await card.getByRole('link', { name: 'Enlace del pie' }).click();
    await expect(page).toHaveURL(/\/_kit$/);
    await card.getByText('Un solo enlace cubre la tarjeta').click({ force: true });

    await expect(page).toHaveURL(/\/informacion$/);
  });

  test('keeps the width of a button while it loads', async ({ page }) => {
    const primitives = await openKit(page);
    const loading = primitives.locator('#demo-buttons [mu-button].is-loading');

    for (const button of await loading.all()) {
      const widths = await button.evaluate((element) => {
        const busy = element.getBoundingClientRect().width;
        element.classList.remove('is-loading');
        const idle = element.getBoundingClientRect().width;
        element.classList.add('is-loading');
        return [busy, idle];
      });
      expect(widths[0]).toBeCloseTo(widths[1] ?? 0, 1);
    }
    expect(await loading.count()).toBe(4);
  });

  test('stands still with reduced motion, with nothing half drawn', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    const primitives = await openKit(page);
    const countdown = primitives.locator('#demo-countdown');

    await countdown.getByRole('button', { name: 'Avanzar un segundo' }).click();
    await expect(countdown.locator('.strip.is-rolling').first()).toBeAttached();

    expect(await primitives.evaluate(animationsInside)).toBe(0);
    // Every digit shows its new face, in place.
    const offsets = await countdown.locator('mu-rolling-digit').evaluateAll((digits) =>
      digits.map((digit) => {
        const face = digit.querySelector('.face:last-child');
        return (face?.getBoundingClientRect().top ?? 0) - digit.getBoundingClientRect().top;
      }),
    );
    for (const offset of offsets) expect(Math.abs(offset)).toBeLessThan(0.5);
  });

  test('moves when motion is welcome', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'no-preference' });
    const primitives = await openKit(page);

    expect(await primitives.evaluate(animationsInside)).toBeGreaterThan(0);
  });

  test('fits every word of the countdown in its cell on the narrowest phone', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 700 });
    const primitives = await openKit(page);

    const spare = await primitives.locator('mu-countdown .cell').evaluateAll((cells) =>
      cells.map((cell) => {
        const unit = cell.querySelector('.unit')?.getBoundingClientRect().width ?? 0;
        return cell.getBoundingClientRect().width - unit;
      }),
    );

    expect(spare).toHaveLength(8);
    for (const room of spare) expect(room).toBeGreaterThanOrEqual(0);
  });

  test('adds the local time of the player', async ({ page }) => {
    const primitives = await openKit(page);

    await expect(primitives.locator('mu-zoned-time').first()).toContainText('en tu zona');
  });

  test('has no horizontal scroll and no console problems', async ({ page }) => {
    const problems = consoleProblems(page);

    await openKit(page);

    for (const width of [320, 390, 1440]) {
      await page.setViewportSize({ width, height: 900 });
      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
      );
      expect(overflow, `overflow at ${String(width)} px`).toBe(0);
    }
    expect(problems).toEqual([]);
  });
});
