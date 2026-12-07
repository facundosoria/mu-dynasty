import type { Page } from '@playwright/test';
import { CLIENT_SUM } from '../../../mocks/fixtures/downloads';
import { consoleProblems } from '../../fixtures/console';
import { desktopBrowsersOnly } from '../../fixtures/journeys';
import { expect, test } from '../../fixtures/scenario';
import { openPalette, palette, searchFor } from '../../fixtures/search';
import { DESKTOP } from '../../fixtures/shell';
import { avoidWebKitTransitionCrash, levelSlider, whenHydrated } from '../../fixtures/wiki';

const heading = (page: Page, name: string) => page.getByRole('heading', { level: 1, name });

/** From the downloads page: copy the sum and open a common problem. */
async function copySumAndOpenAProblem(page: Page, browserName: string): Promise<void> {
  await expect(heading(page, 'Descargas')).toBeVisible();
  await page.getByRole('button', { name: 'Copiar la suma SHA-256 de Cliente completo' }).click();
  await expect(page.locator('mu-toast-outlet')).toContainText('Suma copiada');
  // Only Chromium lets a test read the clipboard.
  if (browserName === 'chromium') {
    expect(await page.evaluate<string>('navigator.clipboard.readText()')).toBe(CLIENT_SUM);
  }

  const question = page.locator('mu-faq-list summary').filter({ hasText: 'antivirus' });
  // The block hydrates when it comes into view: a click in that very instant is lost.
  await question.scrollIntoViewIfNeeded();
  await expect(page.locator('mu-faq-list [jsaction]')).toHaveCount(0);
  await question.click();

  await expect(page.locator('mu-faq-list details[open]')).toContainText('SHA-256');
}

test.describe('journey 3: download @w7a', () => {
  test.beforeEach(async ({ context, scenario, browserName, page }) => {
    await avoidWebKitTransitionCrash(page, browserName);
    await scenario('live');
    if (browserName === 'chromium') {
      await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    }
  });

  test('from the home page to a common problem', async ({ page, browserName }) => {
    const problems = consoleProblems(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    await page.getByRole('main').getByRole('link', { name: 'Descargar cliente' }).click();

    await copySumAndOpenAProblem(page, browserName);
    expect(problems).toEqual([]);
  });

  test('from the downloads page to a common problem', async ({ page, browserName }) => {
    const problems = consoleProblems(page);
    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await copySumAndOpenAProblem(page, browserName);

    expect(problems).toEqual([]);
  });
});

test.describe('journey 4: looking for an item @w7a', () => {
  desktopBrowsersOnly();
  test.use({ viewport: DESKTOP });

  test('searches it, raises it to +15 excellent and compares its set', async ({
    page,
    scenario,
    browserName,
  }) => {
    const problems = consoleProblems(page);
    await avoidWebKitTransitionCrash(page, browserName);
    await scenario('live');
    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await openPalette(page);
    await searchFor(page, 'dragon armor');
    await palette(page)
      .getByRole('option', { name: /^Dragon Armor/ })
      .first()
      .click();
    await expect(heading(page, 'Dragon Armor')).toBeVisible();
    await whenHydrated(page);
    await levelSlider(page).press('End');
    await page.getByRole('button', { name: 'Excellent' }).click();
    await expect(page).toHaveURL(/nivel=15/);
    await expect(page).toHaveURL(/exc=true/);
    await expect(page.getByRole('heading', { level: 1 })).toHaveAttribute(
      'data-quality',
      'excellent',
    );
    await page.getByRole('link', { name: 'Comparar el set' }).click();

    await expect(page).toHaveURL(/\/wiki\/sets\/dragon-1\?nivel=15/);
    await expect(heading(page, 'Set Dragon')).toBeVisible();
    expect(problems).toEqual([]);
  });
});

const REFINING = 'Cómo se refina en MU Dynasty';

/** From a note: follow its link to an item of the wiki and come back. */
async function visitTheLinkedItemAndReturn(page: Page): Promise<void> {
  await expect(heading(page, REFINING)).toBeVisible();
  await page.locator('mu-rich-text').getByRole('link', { name: 'Dragon Armor' }).click();
  await expect(heading(page, 'Dragon Armor')).toBeVisible();

  await page.goBack();

  await expect(page).toHaveURL(/\/noticias\/como-se-refina-en-mu-dynasty$/);
  await expect(heading(page, REFINING)).toBeVisible();
}

test.describe('journey 5: reading a note @w7a', () => {
  desktopBrowsersOnly();
  test.beforeEach(async ({ page, scenario, browserName }) => {
    await avoidWebKitTransitionCrash(page, browserName);
    await scenario('live');
  });

  test('from the home page to an item of the wiki and back', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto('/', { waitUntil: 'networkidle' });
    const note = page.getByRole('main').getByRole('link', { name: REFINING });
    // The block hydrates when it comes into view: a click in that very instant is lost.
    await note.scrollIntoViewIfNeeded();
    await expect(
      page.locator('mu-home-news[jsaction], mu-home-news [jsaction*="click"]'),
    ).toHaveCount(0);
    await page.evaluate('new Promise((done) => setTimeout(done, 500))');

    await note.click();

    await visitTheLinkedItemAndReturn(page);
    expect(problems).toEqual([]);
  });

  test('from the listing to an item of the wiki and back', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await page.getByRole('main').getByRole('link', { name: REFINING }).click();

    await visitTheLinkedItemAndReturn(page);
    expect(problems).toEqual([]);
  });
});

test.describe('journey 6: the ranking @w7a', () => {
  desktopBrowsersOnly();
  test.use({ viewport: DESKTOP });

  test('filters by class, finds a character and looks at the guilds', async ({
    page,
    scenario,
  }) => {
    const problems = consoleProblems(page);
    await scenario('live');
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    const table = page.getByRole('table', { name: 'Ranking de personajes', exact: true });

    await page
      .getByRole('group', { name: 'Filtrar por clase' })
      .getByRole('button', { name: 'Fairy Elf', exact: true })
      .click();
    await expect(page).toHaveURL(/clase=elf/);
    // The address changes before the rows do.
    await expect(table.locator('tbody tr').filter({ hasNotText: 'Elf' })).toHaveCount(0);
    const row = table.locator('tbody tr').nth(4);
    const name = (await row.locator('th, td').nth(1).innerText()).split('\n')[0]?.trim() ?? '';
    await page.getByRole('searchbox', { name: 'Buscar personaje' }).fill(name);
    await page.getByRole('button', { name: 'Ir al puesto' }).click();

    const found = table.locator('tbody tr[aria-current="true"]');
    await expect(found).toContainText(name);
    await expect(found).toBeInViewport();
    await page.getByRole('tab', { name: 'Guilds', exact: true }).click();

    await expect(page.getByRole('table', { name: 'Ranking de guilds', exact: true })).toBeVisible();
    await expect(page).toHaveURL(/vista=guilds/);
    expect(problems).toEqual([]);
  });
});

test.describe('journey 12: without JavaScript @w7a', () => {
  desktopBrowsersOnly();

  for (const [what, path, title, text] of [
    ['a note', '/noticias/como-se-refina-en-mu-dynasty', REFINING, 'Por qué importa el tier'],
    ['an item of the wiki', '/wiki/items/dragon-armor-8-1', 'Dragon Armor', 'Defensa'],
  ] as const) {
    test(`shows ${what}`, async ({ browser, baseURL }) => {
      const context = await browser.newContext({
        javaScriptEnabled: false,
        baseURL: baseURL ?? '',
      });
      await context.addCookies([{ name: 'mu_scenario', value: 'live', url: baseURL ?? '' }]);
      const page = await context.newPage();

      await page.goto(path);

      await expect(heading(page, title)).toBeVisible();
      await expect(page.getByRole('main')).toContainText(text);
      await context.close();
    });
  }

  test('shows the home page', async ({ browser, baseURL }) => {
    const context = await browser.newContext({ javaScriptEnabled: false, baseURL: baseURL ?? '' });
    const page = await context.newPage();

    await page.goto('/');

    await expect(heading(page, 'MU Dynasty · Reforge')).toBeVisible();
    await expect(
      page.getByRole('main').getByRole('link', { name: /Pre-registrarme|Crear cuenta/ }),
    ).not.toHaveCount(0);
    await context.close();
  });
});
