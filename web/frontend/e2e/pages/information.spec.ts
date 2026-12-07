/// <reference lib="dom" />
import type { Locator, Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { settled } from '../fixtures/settled';
import { watchLayoutShift } from '../fixtures/shell';

const SECTIONS = [
  ['rates', 'Rates'],
  ['version', 'Versión y clases'],
  ['sistema', 'Lo propio del servidor'],
  ['eventos', 'Eventos'],
  ['comandos', 'Comandos'],
  ['reglas', 'Reglas'],
  ['faq', 'Preguntas frecuentes'],
] as const;

const PHONE = { width: 390, height: 844 };
const DESKTOP = { width: 1440, height: 900 };

const index = (page: Page): Locator =>
  page.getByRole('navigation', { name: 'Secciones de la página' });

/** Whether the section starts just under the header: in sight, and not hidden by it. */
async function expectAtTop(section: Locator): Promise<void> {
  const header = await section.page().locator('mu-header').boundingBox();
  const below = Math.floor(header?.height ?? Number.NaN);
  const top = async () => Math.round((await section.boundingBox())?.y ?? Number.NaN);
  await expect.poll(top).toBeLessThanOrEqual(below + 32);
  await expect.poll(top).toBeGreaterThanOrEqual(below - 1);
}

test.describe('information page @w4d', () => {
  test.use({ viewport: DESKTOP });

  for (const scenario of ['pre-launch', 'live'] as const) {
    test(`shows its seven sections in ${scenario}`, async ({ page, scenario: choose }) => {
      const problems = consoleProblems(page);
      await choose(scenario);

      await page.goto('/informacion', { waitUntil: 'networkidle' });

      await expect(page.getByRole('heading', { level: 1 })).toHaveText('Información del servidor');
      await expect(page.getByRole('main').getByRole('heading', { level: 2 })).toHaveText(
        SECTIONS.map(([, title]) => title),
      );
      for (const [id, title] of SECTIONS) {
        await expect(page.locator(`section#${id}`)).toHaveAccessibleName(title);
      }
      for (const label of ['Zen', 'Puntos por nivel']) {
        await expect(page.locator('#rates').getByRole('row', { name: label })).toContainText(
          'A confirmar',
        );
      }
      await expect(
        page.locator('mu-information-page').getByRole('link', { name: 'Crear cuenta' }),
      ).toHaveAttribute('href', '/registro');
      expect(problems).toEqual([]);
    });
  }

  test('is rendered whole on the server', async ({ request }) => {
    const response = await request.get('/informacion', {
      headers: { cookie: 'mu_scenario=live' },
    });
    const html = await response.text();

    expect(response.status()).toBe(200);
    for (const text of [
      'Puntos por nivel',
      'Dark Knight',
      'Ancient sets',
      'Blood Castle',
      '/pkclear',
      'Ver las reglas completas',
      '¿Dónde reporto un bug?',
      'content="Rates, versión, clases, eventos, comandos y reglas de MU Dynasty · Reforge."',
    ]) {
      expect(html).toContain(text);
    }
  });

  test('marks in the index the section being read', async ({ page, scenario }) => {
    await scenario('live');
    await page.goto('/informacion', { waitUntil: 'networkidle' });
    await expect(index(page).getByRole('link', { name: 'Rates' })).toHaveAttribute(
      'aria-current',
      'location',
    );

    await page.locator('section#comandos').evaluate((section) => {
      section.scrollIntoView();
    });

    await expect(index(page).getByRole('link', { name: 'Comandos' })).toHaveAttribute(
      'aria-current',
      'location',
    );
  });

  test('opens at the section of the anchor', async ({ page, scenario }) => {
    await scenario('live');

    await page.goto('/informacion#eventos', { waitUntil: 'networkidle' });

    await expectAtTop(page.locator('#eventos'));
  });

  test.describe('on the way to another page', () => {
    // Playwright's WebKit on Windows, and only that one, crashes while a page transition runs
    // and the HTML of the next page arrives. Without the API the navigation is instant, as in
    // a browser that lacks it (02-frontend.md §7.7). Everywhere else the transition runs.
    test.beforeEach(async ({ page, browserName }) => {
      if (process.platform === 'win32' && browserName === 'webkit') {
        await page.addInitScript('delete Document.prototype.startViewTransition');
      }
    });

    test('lists the first eight rules and leads to the rest', async ({ page }) => {
      await page.goto('/informacion', { waitUntil: 'networkidle' });
      const rules = page.locator('#reglas');
      await rules.scrollIntoViewIfNeeded();

      await expect(rules.getByRole('listitem')).toHaveCount(8);
      await expect(rules).toContainText('Borrador a revisar');
      await rules.getByRole('link', { name: 'Ver las reglas completas' }).click();

      await expect(page).toHaveURL(/\/legal\/reglas$/);
      await expect(page.getByRole('heading', { level: 1 })).toHaveText('Reglas del servidor');
    });
  });

  test('keeps the focus on a link while the page goes on hydrating', async ({ page }) => {
    await page.goto('/informacion', { waitUntil: 'networkidle' });
    const link = page.locator('#sistema').getByRole('link', { name: 'guía de refinamiento' });

    // Reaching it brings its section into sight, which is when a deferred one would hydrate.
    await link.focus();
    await settled(page);

    await expect(link).toBeFocused();
  });

  test('opens one answer at a time, with the keyboard', async ({ page }) => {
    await page.goto('/informacion#faq', { waitUntil: 'networkidle' });
    const faq = page.locator('#faq');
    const question = (name: string) => faq.locator('summary', { hasText: name });
    const open = faq.locator('details[open]');
    await expect(question('¿Es gratis?')).toBeVisible();

    await question('¿Es gratis?').press('Enter');
    await expect(open).toHaveCount(1);
    await expect(open).toContainText('Jugar es gratis');

    await question('¿Dónde reporto un bug?').press('Space');
    await expect(open).toHaveCount(1);
    await expect(open).toContainText('Reportarlo puede tener premio');
  });

  test('says what to do when there is nothing to show', async ({ page, scenario }) => {
    await scenario('empty');

    await page.goto('/informacion', { waitUntil: 'networkidle' });
    await page.locator('#faq').scrollIntoViewIfNeeded();

    await expect(page.locator('#eventos')).toContainText('No hay eventos programados por ahora');
    await expect(page.locator('#faq')).toContainText('Todavía no cargamos preguntas');
    await expect(page.locator('#faq').getByRole('link', { name: /Ir a Discord/ })).toBeVisible();
  });

  test('keeps standing when every section fails', async ({ page, scenario }) => {
    await scenario('errors');

    await page.goto('/informacion', { waitUntil: 'networkidle' });

    await expect(page.getByRole('main').getByRole('heading', { level: 2 })).toHaveText(
      SECTIONS.map(([, title]) => title),
    );
    for (const [id] of SECTIONS) {
      const section = page.locator(`#${id}`);
      await section.scrollIntoViewIfNeeded();
      await expect(section.getByRole('button', { name: 'Reintentar' })).toBeVisible();
    }
    await expect(index(page).getByRole('link')).toHaveCount(SECTIONS.length);
    await expect(
      page.locator('mu-information-page').getByRole('link', { name: 'Crear cuenta' }),
    ).toBeVisible();
  });
});

test.describe('information page on a phone @w4d', () => {
  test.use({ viewport: PHONE });

  test('folds its sections and does not scroll sideways', async ({ page, scenario }) => {
    const problems = consoleProblems(page);
    await scenario('live');

    await page.goto('/informacion', { waitUntil: 'networkidle' });

    const main = page.getByRole('main');
    await expect(main.locator('.section > mu-disclosure')).toHaveCount(SECTIONS.length);
    await expect(main.locator('.section > mu-disclosure > details[open]')).toHaveCount(1);
    await expect(index(page)).toHaveCount(0);
    for (const [, title] of SECTIONS.slice(1)) {
      await main
        .locator('.section > mu-disclosure > details > summary', { hasText: title })
        .click();
    }
    await expect(page.locator('#eventos')).toContainText('Blood Castle');
    await expect(page.locator('#faq')).toContainText('¿Hay resets?');
    await expect(page.getByRole('table')).toHaveCount(1);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(PHONE.width);
    expect(problems).toEqual([]);
  });

  for (const path of ['/informacion', '/informacion#eventos']) {
    test(`takes over the server layout of ${path} without repeating or moving it`, async ({
      page,
      scenario,
      browserName,
    }) => {
      await scenario('live');
      // Written as text: the end to end sources are type checked without the DOM.
      await page.addInitScript(`
        window.__muRepeated = [];
        new MutationObserver(() => {
          const seen = new Set();
          for (const { id } of document.querySelectorAll('main [id]')) {
            if (seen.has(id)) window.__muRepeated.push(id);
            seen.add(id);
          }
        }).observe(document, { childList: true, subtree: true });
      `);
      const shift = browserName === 'chromium' ? await watchLayoutShift(page) : null;

      await page.goto(path, { waitUntil: 'networkidle' });
      await expect(page.locator('.section > mu-disclosure')).toHaveCount(SECTIONS.length);

      expect(await page.evaluate('window.__muRepeated')).toEqual([]);
      // Only Chromium reports layout shifts. Entering by an anchor is left out: the browser
      // paints the folded page before it knows which section the address points at.
      if (shift && !path.includes('#')) expect(await shift()).toBeLessThan(0.05);
    });
  }

  test('opens the section of the anchor', async ({ page, scenario }) => {
    await scenario('live');

    await page.goto('/informacion#eventos', { waitUntil: 'networkidle' });

    await expect(page.locator('#eventos > mu-disclosure > details')).toHaveAttribute('open', '');
    await expectAtTop(page.locator('#eventos'));
  });
});

for (const { zone, times } of [
  { zone: 'America/Argentina/Buenos_Aires', times: /^01:00$/ },
  { zone: 'Europe/Madrid', times: /^0[56]:00 \(01:00\)$/ },
]) {
  test.describe(`events seen from ${zone} @w4d`, () => {
    test.use({ viewport: DESKTOP, timezoneId: zone });

    test('shows the times of that zone', async ({ page, scenario }) => {
      const problems = consoleProblems(page);
      await scenario('live');

      await page.goto('/informacion#eventos', { waitUntil: 'networkidle' });

      const row = page.locator('#eventos').getByRole('row', { name: /Blood Castle/ });
      await expect(row.locator('mu-event-times li').first()).toHaveText(times);
      await expect(row.locator('mu-event-countdown')).toContainText(/en \d|En curso|Ahora/);
      expect(problems).toEqual([]);
    });
  });
}
