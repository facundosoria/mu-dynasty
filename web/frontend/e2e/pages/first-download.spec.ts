import type { Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { settled } from '../fixtures/settled';
import { DESKTOP, PHONE } from '../fixtures/shell';

/** The definition of the menu of narrow screens, which only its own chunk has. */
const MENU_MARK = /\[\[.mu-mobile-drawer.\]\]/;
/** The script of the challenge, which only the code of the registration asks for. */
const REGISTRATION_MARK = 'turnstile/v0/api.js';

/** Whether a script the page has already received is the menu. */
function watchMenuDownload(page: Page): () => boolean {
  let found = false;
  page.on('response', (response) => {
    if (!response.url().endsWith('.js')) return;
    void response.text().then(
      (body) => (found ||= MENU_MARK.test(body)),
      // A body still on its way when the test ends tells nothing.
      () => undefined,
    );
  });
  return () => found;
}

test.describe('what the frame leaves for later @w2y', () => {
  test.use({ viewport: PHONE });

  test('downloads the menu when the player reaches for it', async ({ page }) => {
    const problems = consoleProblems(page);
    const downloaded = watchMenuDownload(page);
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    expect(downloaded()).toBe(false);
    const toggle = page.getByRole('button', { name: 'Menú' });

    await toggle.focus();
    await expect.poll(downloaded).toBe(true);
    await toggle.click();

    await expect(page.getByRole('dialog', { name: 'Menú' })).toBeVisible();
    expect(problems).toEqual([]);
  });

  test('opens the menu with a press and nothing before it', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await page.getByRole('button', { name: 'Menú' }).dispatchEvent('click');

    await expect(page.getByRole('dialog', { name: 'Menú' })).toBeVisible();
  });

  test('keeps the announcer of the page out of sight, and speaking', async ({ page }) => {
    await page.setViewportSize(DESKTOP);
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await page
      .getByRole('navigation', { name: 'Principal' })
      .getByRole('link', { name: 'Noticias' })
      .click();

    const announcer = page.locator('.cdk-live-announcer-element');
    await expect(announcer).toHaveText('Noticias · MU Dynasty');
    await expect(announcer).toHaveAttribute('aria-live', 'polite');
    await expect(announcer).toHaveCSS('position', 'absolute');
    const box = await announcer.boundingBox();
    expect([box?.width, box?.height]).toEqual([1, 1]);
  });

  test('gives the button under the bar the press that leaves a field', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    // A field, and a button where the bar is drawn once the field is left.
    await page.evaluate(`
      const field = document.createElement('input');
      field.setAttribute('aria-label', 'Campo de prueba');
      const button = document.createElement('button');
      button.textContent = 'Enviar prueba';
      button.style.cssText = 'position: fixed; inset: auto 0 8px; block-size: 40px';
      button.addEventListener('click', () => { button.textContent = 'Enviado'; });
      document.querySelector('main').append(field, button);
    `);
    const bar = page.getByRole('navigation', { name: 'Barra de accesos' });
    await page.getByRole('textbox', { name: 'Campo de prueba' }).focus();
    await expect(bar).toBeHidden();
    const box = await page.getByRole('button', { name: 'Enviar prueba' }).boundingBox();
    if (!box) throw new Error('The button is not on screen');

    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    await page.mouse.down();
    // A press of a person lasts: long enough for the page to be drawn again.
    await settled(page);
    await page.mouse.up();

    await expect(page.getByRole('button', { name: 'Enviado' })).toBeAttached();
    await expect(bar).toBeVisible();
  });

  for (const [path, width] of [
    ['/', 1440],
    ['/ranking', 1440],
    ['/ranking', 390],
  ] as const) {
    test(`draws the letters of the logo on ${path} at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.goto(path, { waitUntil: 'networkidle' });

      // The footer has the horizontal logo at every width, letters included.
      const widths = await page.evaluate<number[]>(
        `Array.from(document.querySelectorAll('mu-footer mu-logo use'), (use) => use.getBBox().width)`,
      );

      expect(widths).toHaveLength(3);
      for (const drawn of widths) expect(drawn).toBeGreaterThan(5);
    });
  }
});

test.describe('what a phone downloads with a page @w2y', () => {
  // A screen that nothing can hover, where links used to be fetched for being on it.
  test.use({ viewport: PHONE, hasTouch: true, isMobile: true });
  test.skip(({ browserName }) => browserName !== 'chromium', 'Only Chromium emulates it here');

  test('leaves the routes of the frame until a link is reached', async ({ page }) => {
    const scripts: string[] = [];
    page.on('request', (request) => {
      if (request.resourceType() === 'script') scripts.push(request.url());
    });
    await page.goto('/', { waitUntil: 'networkidle' });
    expect(await page.evaluate<boolean>(`matchMedia('(hover: none)').matches`)).toBe(true);
    // The footer comes into view too, with its links.
    await page.getByRole('contentinfo').scrollIntoViewIfNeeded();
    await settled(page);
    await page.waitForLoadState('networkidle');
    const loaded = scripts.length;

    await page.getByRole('banner').getByRole('link', { name: 'Crear cuenta' }).focus();

    await expect.poll(() => scripts.length).toBeGreaterThan(loaded);
    const first = new Set(scripts.slice(0, loaded));
    // Nothing of the registration came before: its code is what reaching the link brought.
    const brought = await Promise.all(
      scripts.slice(loaded).map(async (url) => (await page.request.get(url)).text()),
    );
    expect(brought.some((body) => body.includes(REGISTRATION_MARK))).toBe(true);
    const before = await Promise.all(
      [...first].map(async (url) => (await page.request.get(url)).text()),
    );
    expect(before.some((body) => body.includes(REGISTRATION_MARK))).toBe(false);
  });
});

/** What a first visit leaves for later, told apart by what only the code of each has. */
const LATER = {
  footer: /\[\[.mu-footer.\]\]/,
  wayUp: /\[\[.mu-back-to-top.\]\]/,
  toasts: /\[\[.mu-toast-outlet.\]\]/,
  announcer: /cdk-live-announcer-element/,
  scenarios: /\[\[.mu-scenario-panel.\]\]/,
} as const;
type Later = keyof typeof LATER;

/** Which of them the scripts requested so far hold. */
function watchLater(page: Page): () => Promise<Later[]> {
  const scripts: string[] = [];
  page.on('request', (request) => {
    if (request.resourceType() === 'script') scripts.push(request.url());
  });
  return async () => {
    const bodies = await Promise.all(
      scripts.map(async (url) => (await page.request.get(url)).text()),
    );
    return (Object.keys(LATER) as Later[]).filter((name) =>
      bodies.some((body) => LATER[name].test(body)),
    );
  };
}

test.describe('what a first visit leaves for later @w2z', () => {
  test.use({ viewport: PHONE, hasTouch: true, isMobile: true });
  test.skip(({ browserName }) => browserName !== 'chromium', 'Only Chromium emulates it here');

  test('draws the frame without downloading what nobody has asked for', async ({ page }) => {
    const problems = consoleProblems(page);
    const downloaded = watchLater(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    // All of it came drawn from the server.
    await expect(page.getByRole('contentinfo')).toBeAttached();
    await expect(page.getByRole('button', { name: 'Escenarios' })).toBeVisible();
    // Out of sight at the top of the page.
    await expect(page.locator('mu-back-to-top button')).toBeAttached();
    expect(await downloaded()).toEqual([]);
    expect(problems).toEqual([]);
  });

  test('fetches what may have to speak once the player presses anything', async ({ page }) => {
    const downloaded = watchLater(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    await page.keyboard.press('Shift');

    await expect.poll(downloaded).toEqual(['toasts', 'announcer']);
  });

  test('wakes the footer as it comes into view', async ({ page }) => {
    const downloaded = watchLater(page);
    await page.goto('/', { waitUntil: 'networkidle' });
    const motion = page.getByRole('button', { name: 'Reducir animaciones' });

    await motion.scrollIntoViewIfNeeded();
    await expect.poll(downloaded).toContain('footer');
    await motion.click();

    await expect(motion).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('html')).toHaveAttribute('data-motion', 'reduced');
  });

  test('wakes the footer at once for a player who asked for less motion', async ({ page }) => {
    await page.addInitScript(`localStorage.setItem('mu:preferences', '{"reducedMotion":true}')`);
    const downloaded = watchLater(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    await expect.poll(downloaded).toContain('footer');
    await expect(page.getByRole('button', { name: 'Reducir animaciones' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );
  });

  test('opens the scenarios with the first press on their button', async ({ page }) => {
    const downloaded = watchLater(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    await page.getByRole('button', { name: 'Escenarios' }).click();

    await expect(page.getByRole('button', { name: /^live Servidor en línea/ })).toBeVisible();
    expect(await downloaded()).toContain('scenarios');
  });

  test('goes back to the start with the first press on the way up', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });
    await page.evaluate(
      'window.scrollTo({ top: document.body.scrollHeight, behavior: "instant" })',
    );

    await page.getByRole('button', { name: 'Volver arriba' }).click();

    await expect.poll(() => page.evaluate<number>('window.scrollY')).toBe(0);
  });
});
