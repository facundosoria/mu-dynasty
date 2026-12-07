import { readFile } from 'node:fs/promises';
import type { Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { watchCspViolations, expectNoCspViolations } from '../fixtures/csp';
import { artLoaded, largestPaint, sceneBoxes } from '../fixtures/home';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE, overflowsSideways, watchLayoutShift } from '../fixtures/shell';

const NAME = 'MU Dynasty · Reforge';
const FACTS = { name: 'Datos clave del servidor' };
const TABLET = { width: 768, height: 1024 };

const hero = (page: Page) => page.locator('mu-hero');

async function open(page: Page): Promise<void> {
  await page.goto('/', { waitUntil: 'networkidle' });
}

test.describe('home page @w4a', () => {
  test.use({ viewport: DESKTOP });

  test('arrives complete from the server', async ({ request }) => {
    const response = await request.get('/', { headers: { cookie: 'mu_scenario=pre-launch' } });
    const html = await response.text();

    expect(response.status()).toBe(200);
    expect(html).toContain(`<title>${NAME}</title>`);
    expect(html).toMatch(/<h1[^>]*>.*?aria-label="MU Dynasty · Reforge"/s);
    expect(html).toContain('hora de Argentina');
    expect(html).toContain('role="timer"');
    expect(html).toContain('Pre-registrarme');
    expect(html).toContain('href="/descargas"');
    expect(html).toContain('Cada tier sube distinto');
    expect(html).toContain('property="og:image" content="');
    expect(html).toContain('/img/hero/storm-1280.webp');
    expect(html).toContain('Servidor privado de MU Online Season 6 Ep. 3');
  });

  test('is written without style attributes', async ({ request }) => {
    const html = await (await request.get('/')).text();
    // The text of scripts and style sheets is not markup.
    const markup = html.replace(/<(script|style)[^>]*>.*?<\/\1>/gs, '');

    expect(markup).not.toMatch(/<[^>]+\sstyle=/);
  });

  test('hydrates without warnings and within the policy', async ({ page }) => {
    const problems = consoleProblems(page);
    await watchCspViolations(page);

    await open(page);
    await artLoaded(page);

    expect(problems).toEqual([]);
    await expectNoCspViolations(page);
  });

  test('offers to pre-register before the opening, with the facts', async ({ page }) => {
    await open(page);

    await expect(page.getByRole('heading', { level: 1, name: NAME })).toBeVisible();
    await expect(hero(page).getByRole('timer', { name: 'Falta para la apertura' })).toBeVisible();
    await expect(hero(page).getByText('Fecha de ejemplo · a confirmar')).toBeVisible();
    await expect(hero(page).getByRole('link', { name: 'Pre-registrarme' })).toHaveAttribute(
      'href',
      '/registro',
    );
    await expect(hero(page).getByRole('button', { name: 'Agregar al calendario' })).toHaveCount(0);
    const quick = hero(page).getByRole('navigation', { name: 'Accesos rápidos' });
    await expect(quick.getByRole('link')).toHaveCount(3);
    await expect(page.getByRole('group', FACTS).locator('mu-stat')).toHaveCount(5);
    await expect(page.getByRole('heading', { name: 'Qué tiene de especial' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Sumate a la comunidad' })).toBeAttached();
  });

  test('adds the opening to the calendar once the date is confirmed', async ({
    page,
    scenario,
  }) => {
    await scenario('pre-launch-confirmed');
    await open(page);
    const downloading = page.waitForEvent('download');

    await hero(page).getByRole('button', { name: 'Agregar al calendario' }).click();
    const download = await downloading;

    expect(download.suggestedFilename()).toBe('mu-dynasty-apertura.ics');
    const file = await readFile(await download.path(), 'utf8');
    expect(file).toMatch(/^BEGIN:VCALENDAR\r\nVERSION:2\.0\r\n/);
    expect(file).toMatch(/\r\nDTSTART:\d{8}T\d{6}Z\r\n/);
    expect(file).toContain('SUMMARY:Gran apertura de MU Dynasty · Reforge');
    expect(file).toMatch(/END:VCALENDAR\r\n$/);
  });

  test('offers the download and the account once the server is live', async ({
    page,
    scenario,
  }) => {
    await scenario('live');
    await open(page);

    await expect(hero(page).getByText('En línea · 184 jugadores')).toBeVisible();
    await expect(hero(page).getByText('refinamiento propio')).toBeVisible();
    const filled = hero(page).locator('[mu-button][data-variant="primary"]');
    await expect(filled).toHaveCount(1);
    await expect(filled).toHaveText('Descargar cliente');
    await expect(hero(page).getByRole('link', { name: 'Crear cuenta' })).toBeVisible();
    await expect(hero(page).getByRole('link', { name: 'Ver ranking' })).toBeVisible();
    await expect(hero(page).getByRole('timer')).toHaveCount(0);
    const facts = page.getByRole('group', FACTS);
    await expect(facts.locator('mu-stat')).toHaveCount(6);
    await expect(facts.locator('mu-stat').last()).toContainText('184');
    // The six facts share one row.
    const rows = await facts
      .locator('mu-stat')
      .evaluateAll((stats) => new Set(stats.map((stat) => stat.getBoundingClientRect().y)).size);
    expect(rows).toBe(1);
  });

  test('says the live server is down', async ({ page, scenario }) => {
    await scenario('live-offline');
    await open(page);

    await expect(hero(page).getByText('Fuera de línea')).toBeVisible();
    await expect(page.getByRole('group', FACTS).locator('mu-stat')).toHaveCount(5);
  });

  test('goes live by itself when the countdown ends', async ({ page, scenario }) => {
    test.setTimeout(60_000);
    const problems = consoleProblems(page);
    await scenario('launch-imminent');
    await page.goto('/');
    await expect(hero(page).getByRole('link', { name: 'Pre-registrarme' })).toBeVisible();
    let navigations = 0;
    page.on('load', () => navigations++);

    await expect(hero(page).getByRole('link', { name: 'Crear cuenta' })).toBeVisible({
      timeout: 40_000,
    });

    await expect(hero(page).getByText('En línea · 184 jugadores')).toBeVisible();
    expect(navigations).toBe(0);
    expect(problems).toEqual([]);
  });

  test('stays whole when the API fails', async ({ page, scenario }) => {
    await scenario('errors');
    await open(page);

    await expect(page.getByRole('heading', { level: 1, name: NAME })).toBeVisible();
    await expect(hero(page).getByText('Fecha a confirmar')).toBeVisible();
    await expect(hero(page).getByRole('link', { name: 'Pre-registrarme' })).toBeVisible();
    await expect(hero(page).getByRole('timer')).toHaveCount(0);
    await expect(page.getByRole('group', FACTS)).toHaveCount(0);
    // Only the news, further down, says it failed: neither the hero nor the facts do.
    const alerts = page.getByRole('main').getByRole('alert');
    await expect(alerts).toHaveCount(1);
    await expect(page.locator('mu-home-news').getByRole('alert')).toHaveCount(1);
    await expect(page.getByRole('heading', { name: 'Qué tiene de especial' })).toBeVisible();
  });

  test('paints the landscape first, and preloads no other image', async ({ page, browserName }) => {
    test.skip(browserName !== 'chromium', 'The largest paint is only reported by Chromium');
    await open(page);

    expect(await largestPaint(page)).toMatch(/\/img\/hero\/storm-\d+\.(avif|webp)$/);
    await expect(page.locator('link[rel="preload"][as="image"]')).toHaveCount(0);
    const urgent = page.locator('img[fetchpriority="high"]');
    await expect(urgent).toHaveCount(1);
    await expect(urgent).toHaveAttribute('src', '/img/hero/storm-1280.webp');
  });

  test('never fades the landscape in: it is the largest paint', async ({ page }) => {
    await open(page);

    await expect(page.locator('.hero__landscape')).not.toHaveClass(/mu-enter/);
  });

  test('shows nothing that moves with reduced motion', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await open(page);
    await artLoaded(page);

    const running = "document.querySelector('.hero').getAnimations({ subtree: true }).length";
    expect(await page.evaluate(running)).toBe(0);
    const only = page.locator('mu-hero-scene .mu-motion-only');
    // The fire, the bolts with their glints, and the flash.
    await expect(only).toHaveCount(44);
    for (const node of await only.all()) await expect(node).toBeHidden();
  });

  test('has no animation of its own left running once it is off screen', async ({ page }) => {
    await open(page);
    await expect(page.locator('.hero')).not.toHaveAttribute('data-ambient', 'paused');

    await page.evaluate('window.scrollTo(0, document.body.scrollHeight)');

    await expect(page.locator('.hero')).toHaveAttribute('data-ambient', 'paused');
  });

  test('makes its entrance once', async ({ page }) => {
    await open(page);
    await expect(hero(page).locator('.hero-call')).toHaveClass(/mu-enter-rise/);

    const nav = page.getByRole('navigation', { name: 'Principal' });
    await nav.getByRole('link', { name: 'Ranking' }).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Ranking' })).toBeVisible();
    await nav.getByRole('link', { name: 'Inicio' }).click();

    await expect(page.getByRole('heading', { level: 1, name: NAME })).toBeVisible();
    await expect(hero(page).locator('.hero-call')).not.toHaveClass(/mu-enter-rise/);
    await artLoaded(page);
  });

  // Width of the screen, and of the landscape and place of its left edge the board gives.
  for (const [width, drawn, left, height] of [
    [390, 920, -316, 360],
    [360, 920, -331, 360],
    [768, 1440, -415, 600],
    [1024, 1440, -287, 600],
  ] as const) {
    test(`draws the art of the board at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await open(page);
      await artLoaded(page);

      const { art, scene, wings } = await sceneBoxes(page);

      expect(art.height).toBeCloseTo(height, 0);
      expect(scene.width).toBeCloseTo(drawn, 0);
      expect(scene.x).toBeCloseTo(left, 0);
      expect(scene.y).toBeCloseTo(art.y, 0);
      expect((wings.x - scene.x) / scene.width).toBeCloseTo(0.39, 2);
      expect(wings.width / scene.width).toBeCloseTo(0.335, 2);
      expect(wings.height / scene.height).toBeCloseTo(0.58667, 2);
    });
  }

  for (const width of [1280, 1440, 1920]) {
    test(`keeps the wings on the elf at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await open(page);
      await artLoaded(page);

      const { art, scene, wings } = await sceneBoxes(page);

      // The scene covers the hero and keeps the proportion of the landscape.
      expect(scene.width / scene.height).toBeCloseTo(2000 / 1125, 2);
      expect(scene.width).toBeGreaterThanOrEqual(art.width - 1);
      expect(scene.height).toBeGreaterThanOrEqual(art.height - 1);
      expect(scene.x - art.x).toBeCloseTo((art.width - scene.width) * 0.62, 0);
      expect((wings.x - scene.x) / scene.width).toBeCloseTo(0.39, 2);
      expect((wings.y - scene.y) / scene.height).toBeCloseTo(0, 2);
      expect(wings.width / scene.width).toBeCloseTo(0.335, 2);
      expect(wings.height / scene.height).toBeCloseTo(0.58667, 2);
    });
  }

  test('places the art at 1440 × 800 where the approved design does', async ({ page }) => {
    // The height of the hero is the height of the window less the header and the notice.
    await page.setViewportSize({ width: 1440, height: 916 });
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await open(page);
    await artLoaded(page);

    const { art: frame, wings } = await sceneBoxes(page);

    expect(frame.height).toBeCloseTo(800, 0);
    expect(wings.x - frame.x).toBeCloseTo(562, 0);
    expect(wings.y - frame.y).toBeCloseTo(-3, 0);
    expect(wings.width).toBeCloseTo(482, 0);
    expect(wings.height).toBeCloseTo(475, 0);
  });

  for (const name of ['pre-launch-confirmed', 'live', 'errors'] as const) {
    test(`never scrolls sideways at 320 px (${name})`, async ({ page, scenario }) => {
      await scenario(name);
      await page.setViewportSize({ width: 320, height: 640 });

      await open(page);

      expect(await overflowsSideways(page)).toBe(false);
    });
  }

  for (const [viewport, embers, bolts] of [
    [PHONE, 12, 0],
    [TABLET, 28, 4],
    [DESKTOP, 28, 4],
  ] as const) {
    test(`burns ${String(embers)} embers and strikes ${String(bolts)} bolts at ${String(viewport.width)} px`, async ({
      page,
    }) => {
      await page.setViewportSize(viewport);

      await open(page);

      await expect(page.locator('.hero__ember').filter({ visible: true })).toHaveCount(embers);
      const drawn = await page
        .locator('.hero__bolt-group')
        .evaluateAll((groups) => groups.filter((g) => g.getClientRects().length > 0).length);
      expect(drawn).toBe(bolts);
    });
  }

  for (const viewport of [PHONE, TABLET]) {
    test(`leaves the quick links to the bottom bar at ${String(viewport.width)} px`, async ({
      page,
    }) => {
      await page.setViewportSize(viewport);

      await open(page);

      await expect(hero(page).getByRole('navigation', { name: 'Accesos rápidos' })).toBeHidden();
    });
  }

  test('puts the countdown beside the date on a tablet lying down', async ({ page }) => {
    await page.setViewportSize({ width: 1024, height: 768 });

    await open(page);

    const date = await hero(page).locator('mu-launch-date').boundingBox();
    const countdown = await hero(page).getByRole('timer').boundingBox();
    expect(countdown?.x).toBeGreaterThan((date?.x ?? 0) + (date?.width ?? 0));
  });

  for (const [name, viewport] of [
    ['pre-launch', PHONE],
    ['pre-launch', DESKTOP],
    ['live', PHONE],
    ['live', DESKTOP],
  ] as const) {
    test(`loads without moving at ${String(viewport.width)} px (${name})`, async ({
      page,
      scenario,
      browserName,
    }) => {
      test.skip(browserName !== 'chromium', 'Layout shifts are only reported by Chromium');
      await scenario(name);
      await page.setViewportSize(viewport);
      const shift = await watchLayoutShift(page);

      await open(page);

      expect(await shift()).toBeLessThan(0.05);
    });
  }
});
