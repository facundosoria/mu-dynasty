import type { Page } from '@playwright/test';
import { consoleProblems } from '../../fixtures/console';
import { desktopBrowsersOnly } from '../../fixtures/journeys';
import { fakeTurnstile } from '../../fixtures/register';
import { expect, test } from '../../fixtures/scenario';
import { DESKTOP } from '../../fixtures/shell';
import { avoidWebKitTransitionCrash } from '../../fixtures/wiki';

const heading = (page: Page, name: string) => page.getByRole('heading', { level: 1, name });
const nav = (page: Page) => page.getByRole('banner').getByRole('navigation').first();
const main = (page: Page) => page.getByRole('main');
const retry = (page: Page) => main(page).getByRole('button', { name: 'Reintentar' });

/**
 * Brings what still says it failed near the screen, one block at a time: a deferred block shows
 * what it knows once it is seen. Answers how many are left.
 */
async function failedAfterSeeing(page: Page): Promise<number> {
  const first = retry(page).first();
  // It may be gone by the time it is scrolled to: that is the recovery, not a failure.
  if ((await first.count()) > 0) {
    await first.scrollIntoViewIfNeeded({ timeout: 500 }).catch(() => undefined);
  }
  return retry(page).count();
}

/** The pages that ask the API for something, with their title. */
const DATA_PAGES = [
  ['/informacion', 'Información del servidor'],
  ['/noticias', 'Noticias'],
  ['/noticias/como-se-refina-en-mu-dynasty', 'Noticia'],
  ['/ranking', 'Ranking'],
  ['/descargas', 'Descargas'],
  ['/registro', 'Pre-registro'],
  ['/legal/terminos', 'Términos'],
  ['/legal/privacidad', 'Privacidad'],
  ['/legal/reglas', 'Reglas'],
] as const;

test.describe('journey 7: the phase changes @w7a', () => {
  desktopBrowsersOnly();

  test('the countdown ends and the home page goes live without reloading', async ({
    page,
    scenario,
  }) => {
    test.setTimeout(60_000);
    const problems = consoleProblems(page);
    await scenario('launch-imminent');
    await page.goto('/');
    await expect(main(page).getByRole('link', { name: 'Pre-registrarme' })).toBeVisible();
    let loads = 0;
    page.on('load', () => loads++);

    await expect(main(page).getByRole('link', { name: 'Crear cuenta' })).toBeVisible({
      timeout: 40_000,
    });

    await expect(main(page)).toContainText('En línea · 184 jugadores');
    expect(loads).toBe(0);
    expect(problems).toEqual([]);
  });
});

test.describe('journey 8: the server is down @w7a', () => {
  desktopBrowsersOnly();
  test.use({ viewport: DESKTOP });

  test('the home page says so', async ({ page, scenario }) => {
    await scenario('live-offline');
    await page.goto('/', { waitUntil: 'networkidle' });

    await expect(main(page)).toContainText('Fuera de línea');
  });

  test('the rest of the site works', async ({ page, scenario, browserName }) => {
    const problems = consoleProblems(page);
    await avoidWebKitTransitionCrash(page, browserName);
    await scenario('live-offline');
    await page.goto('/noticias', { waitUntil: 'networkidle' });
    await expect(main(page).locator('mu-news-card')).not.toHaveCount(0);

    for (const [link, title] of [
      ['Ranking', 'Ranking'],
      ['Información', 'Información del servidor'],
      ['Descargas', 'Descargas'],
      ['Wiki', 'Wiki de items'],
      ['Noticias', 'Noticias'],
    ] as const) {
      await nav(page).getByRole('link', { name: link, exact: true }).click();

      await expect(heading(page, title)).toBeVisible();
      await expect(retry(page)).toHaveCount(0);
    }
    expect(problems).toEqual([]);
  });
});

test.describe('journey 9: everything fails @w7a', () => {
  desktopBrowsersOnly();
  test.use({ viewport: DESKTOP });

  test('every page with data says so and offers to retry', async ({ page, scenario }) => {
    test.setTimeout(120_000);
    await scenario('errors');
    await fakeTurnstile(page);

    for (const [path, title] of DATA_PAGES) {
      await page.goto(path, { waitUntil: 'networkidle' });

      await expect(heading(page, title), path).toBeVisible();
      await expect(main(page).getByRole('alert').first(), path).toContainText('Algo salió mal');
      await retry(page).first().click();
      await expect(main(page).getByRole('alert').first(), path).toContainText('Algo salió mal');
    }
  });

  test('the navigation keeps working between the failing pages', async ({
    page,
    scenario,
    browserName,
  }) => {
    await avoidWebKitTransitionCrash(page, browserName);
    await scenario('errors');
    await page.goto('/noticias', { waitUntil: 'networkidle' });

    for (const [link, title] of [
      ['Ranking', 'Ranking'],
      ['Información', 'Información del servidor'],
      ['Descargas', 'Descargas'],
      ['Noticias', 'Noticias'],
    ] as const) {
      await nav(page).getByRole('link', { name: link, exact: true }).click();

      await expect(heading(page, title)).toBeVisible();
      await expect(retry(page).first()).toBeVisible();
    }
  });
});

test.describe('journey 10: without a connection @w7a', () => {
  desktopBrowsersOnly();

  for (const [path] of DATA_PAGES) {
    test(`says so on ${path} and recovers when it comes back`, async ({
      page,
      context,
      scenario,
    }) => {
      await scenario('network-down');
      await fakeTurnstile(page);
      await page.goto(path, { waitUntil: 'networkidle' });
      await expect(main(page)).toContainText('Sin conexión');

      // The server answers again, and the browser says that the connection is back.
      await scenario('live');
      await context.setOffline(true);
      // The cut has to last long enough for the application to see it.
      await page.evaluate('new Promise((done) => setTimeout(done, 100))');
      await context.setOffline(false);
      await expect.poll(() => failedAfterSeeing(page)).toBe(0);
      await expect(main(page)).not.toContainText('Sin conexión');
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    });
  }
});
