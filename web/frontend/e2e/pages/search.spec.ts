import type { Page, Response } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { openPalette, palette, results, searchField, searchFor, visit } from '../fixtures/search';
import { DRAGON_ARMOR, avoidWebKitTransitionCrash, openWikiScreen } from '../fixtures/wiki';
import { DESKTOP, PHONE } from '../fixtures/shell';

const option = (page: Page, name: string | RegExp) => palette(page).getByRole('option', { name });

test.describe('opening the search @w6', () => {
  test.use({ viewport: DESKTOP });

  for (const key of ['Control+k', 'Meta+k', '/']) {
    test(`opens with ${key} and gives the focus back with Escape`, async ({ page }) => {
      const problems = consoleProblems(page);
      await visit(page, '/noticias');
      const link = page.getByRole('main').getByRole('link').first();
      await link.focus();

      await page.keyboard.press(key);
      await expect(searchField(page)).toBeFocused();
      await page.keyboard.press('Escape');

      await expect(palette(page)).toBeHidden();
      await expect(link).toBeFocused();
      expect(problems).toEqual([]);
    });
  }

  test('opens with the button of the header and gives the focus back to it', async ({ page }) => {
    await visit(page);
    const button = page.getByRole('banner').getByRole('button', { name: 'Buscar' });

    await button.click();
    await expect(searchField(page)).toBeFocused();
    await page.keyboard.press('Escape');

    await expect(button).toBeFocused();
  });

  test('opens from the menu of a narrow screen, full screen, and goes back to it', async ({
    page,
  }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await page.setViewportSize(PHONE);
    await visit(page);
    const menu = page.getByRole('button', { name: 'Menú', exact: true });

    await menu.click();
    await page
      .getByRole('dialog', { name: 'Menú' })
      .getByRole('button', { name: 'Buscar' })
      .click();
    await expect(searchField(page)).toBeFocused();
    await expect(page.getByRole('dialog', { name: 'Menú' })).toBeHidden();
    // The whole screen: a desktop browser keeps the width of its scrollbar to itself.
    await expect
      .poll(() => palette(page).boundingBox())
      .toMatchObject({ x: 0, y: 0, height: PHONE.height });
    expect((await palette(page).boundingBox())?.width).toBeGreaterThan(PHONE.width - 20);
    await palette(page).getByRole('button', { name: 'Cerrar la búsqueda' }).click();

    await expect(menu).toBeFocused();
  });

  test('leaves / to the field being written in and to the wiki, but not Ctrl+K', async ({
    page,
  }) => {
    // The field of the 404 is on a page that nothing else keeps busy.
    await visit(page, '/no-existe');
    const name = page.getByRole('main').getByRole('searchbox');
    await name.focus();
    await page.keyboard.press('/');
    await expect(name).toHaveValue('/');
    await expect(palette(page)).toHaveCount(0);
    await openPalette(page);
    await page.keyboard.press('Escape');
    await expect(name).toBeFocused();

    await visit(page, '/wiki');
    await page.keyboard.press('/');
    // Ctrl+K afterwards proves that the page was listening.
    await openPalette(page);
    await expect(searchField(page)).toHaveValue('');
  });
});

test.describe('searching @w6', () => {
  test.use({ viewport: DESKTOP });

  test.beforeEach(async ({ page }) => {
    await visit(page);
    await openPalette(page);
  });

  for (const query of ['dragon armor', 'dragn armr']) {
    test(`finds the Dragon Armor typing «${query}»`, async ({ page }) => {
      await searchFor(page, query);

      const items = palette(page).getByRole('group', { name: 'Items' }).getByRole('option');
      await expect(items.first()).toContainText('Dragon Armor');
      await expect(items.first().locator('mu-item-icon img')).toHaveAttribute(
        'src',
        '/img/items/item_8_1_0.png',
      );
      await expect(items.first().locator('mark')).toHaveText(['Dragon', 'Armor']);
    });
  }

  test('answers the same with and without accents', async ({ page }) => {
    await searchFor(page, 'informacion');
    await expect(results(page).first()).toContainText('Información del servidor');
    const plain = await results(page).allTextContents();

    await searchFor(page, 'información');

    await expect(results(page)).toHaveText(plain);
  });

  const DESTINATIONS = [
    [
      'a note by its title',
      'gran apertura',
      /Anunciamos la gran apertura/,
      /\/noticias\/anunciamos/,
    ],
    ['the downloads page', 'descargas', /^Descargas Página/, /\/descargas$/],
    ['the events of the information', 'eventos', /^Eventos Información/, /\/informacion#eventos$/],
  ] as const;

  for (const [name, query, label, address] of DESTINATIONS) {
    test(`goes to ${name}`, async ({ page }) => {
      await searchFor(page, query);

      await option(page, label).click();

      await expect(palette(page)).toBeHidden();
      await expect(page).toHaveURL(address);
      await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
    });
  }

  test('finds an ancient set', async ({ page }) => {
    await searchFor(page, 'warrior ancient');

    const sets = palette(page).getByRole('group', { name: 'Sets' });
    await expect(sets.getByRole('option').first()).toContainText('Warrior');
    await expect(sets.getByRole('option').first()).toContainText('Set ancient');
  });

  test('is worked with the keyboard alone', async ({ page }) => {
    await searchFor(page, 'descargas');
    const field = searchField(page);
    await expect(field).toHaveAttribute('aria-expanded', 'true');
    const count = await results(page).count();

    const last = results(page).nth(count - 1);

    await page.keyboard.press('End');
    await expect(last).toHaveAttribute('aria-selected', 'true');
    await expect(field).toHaveAttribute(
      'aria-activedescendant',
      (await last.getAttribute('id')) ?? '',
    );
    await page.keyboard.press('ArrowDown');
    await expect(results(page).first()).toHaveAttribute('aria-selected', 'true');
    await page.keyboard.press('ArrowUp');
    await expect(results(page).nth(count - 1)).toHaveAttribute('aria-selected', 'true');
    await page.keyboard.press('Home');
    await expect(results(page).first()).toHaveAttribute('aria-selected', 'true');
    await expect(field).toBeFocused();

    await searchField(page).fill('descargas página');
    await expect(results(page).first()).toContainText('Descargas');
    await page.keyboard.press('Enter');

    await expect(page).toHaveURL(/\/descargas$/);
    await expect(page.getByRole('heading', { level: 1 })).toBeFocused();
  });

  test('says it found nothing and offers where to go', async ({ page }) => {
    await searchFor(page, 'zzzzqqqq');

    await expect(palette(page)).toContainText('No encontramos nada para “zzzzqqqq”');
    await expect(results(page)).toHaveCount(4);
  });

  test('remembers what was chosen', async ({ page }) => {
    await searchFor(page, 'descargas');
    await option(page, /^Descargas Página/).click();
    await expect(page).toHaveURL(/\/descargas$/);

    await openPalette(page);

    await expect(
      palette(page).getByRole('group', { name: 'Recientes' }).getByRole('option'),
    ).toHaveText([/Descargas/]);
  });
});

test.describe('the wiki from the search @w6', () => {
  test.use({ viewport: DESKTOP });

  const SHEETS = [
    [
      'the card of an item',
      'dragon armor',
      /^Dragon Armor Armaduras$/,
      DRAGON_ARMOR,
      'Dragon Armor',
    ],
    ['a set', 'dragon set', /^Dragon Set de 5 piezas · DK MG/, '/wiki/sets/dragon-1', 'Dragon'],
    [
      'an ancient set',
      'warrior ancient',
      /^Warrior Set ancient/,
      '/wiki/ancient#warrior',
      'Ancient',
    ],
  ] as const;

  for (const [name, query, label, address, heading] of SHEETS) {
    test(`goes to ${name}`, async ({ page, browserName }) => {
      await avoidWebKitTransitionCrash(page, browserName);
      const problems = consoleProblems(page);
      await visit(page);
      await openPalette(page);
      await searchFor(page, query);

      await option(page, label).first().click();

      await expect(palette(page)).toBeHidden();
      await expect(page).toHaveURL(address);
      await expect(page.getByRole('heading', { level: 1 })).toContainText(heading);
      expect(problems.filter((problem) => !problem.includes('404'))).toEqual([]);
    });
  }

  test('brings the ancient set it was asked for into view, also from its own page', async ({
    page,
  }) => {
    await openWikiScreen(page, '/wiki/ancient');
    await openPalette(page);
    await searchFor(page, 'anonymous ancient');

    await page.keyboard.press('Enter');

    await expect(page).toHaveURL('/wiki/ancient#anonymous');
    await expect(page.locator('[id="anonymous"]')).toBeInViewport();
  });
});

test.describe('the 404 @w6', () => {
  test('opens the search with what was written in its field', async ({ page }) => {
    await visit(page, '/no-existe');

    const field = page.getByRole('main').getByRole('searchbox', { name: 'Buscar en el sitio' });
    await field.fill('dragon');
    await field.press('Enter');

    await expect(searchField(page)).toHaveValue('dragon');
    await expect(results(page).first()).toContainText('Dragon');
  });
});

test.describe('what the search downloads @w6', () => {
  /** The requests of the index, and the scripts that carry MiniSearch. */
  function watch(page: Page) {
    const responses: Response[] = [];
    page.on('response', (response) => responses.push(response));
    return {
      index: () =>
        responses
          .map((r) => new URL(r.url()).pathname)
          .filter((path) => path.startsWith('/search/')),
      async miniSearch(): Promise<number> {
        const scripts = responses.filter((r) => r.url().endsWith('.js') && r.ok());
        const bodies = await Promise.all(scripts.map((r) => r.text()));
        return bodies.filter((body) => body.includes('MiniSearch')).length;
      },
    };
  }

  test('asks for MiniSearch and the index only when first opened, and once', async ({ page }) => {
    const seen = watch(page);
    await visit(page);
    expect(seen.index()).toEqual([]);
    expect(await seen.miniSearch()).toBe(0);

    await openPalette(page);
    await searchFor(page, 'dragon');
    await page.keyboard.press('Escape');
    await openPalette(page);
    await searchFor(page, 'sword');

    expect(seen.index()).toEqual([
      '/search/manifest.json',
      expect.stringMatching(/^\/search\/search-index\.[0-9a-f]{10}\.json$/),
    ]);
    expect(await seen.miniSearch()).toBeGreaterThan(0);
  });
});

test.describe('without the index @w6', () => {
  test.use({ viewport: DESKTOP });

  const FAILURES = [
    ['without a connection', 'Sin conexión', undefined],
    ['when the server fails', 'Algo salió mal', 500],
  ] as const;

  for (const [name, title, status] of FAILURES) {
    test(`says so ${name}, retries and keeps the site working`, async ({ page }) => {
      await page.route('**/search/**', (route) =>
        status ? route.fulfill({ status, body: '' }) : route.abort(),
      );
      await visit(page);
      await openPalette(page);

      await expect(palette(page)).toContainText(title);
      await results(page).filter({ hasText: 'Ranking' }).click();
      await expect(page).toHaveURL(/\/ranking$/);

      await openPalette(page);
      await expect(palette(page)).toContainText(title);
      await page.unroute('**/search/**');
      await palette(page).getByRole('button', { name: 'Reintentar' }).click();
      await searchFor(page, 'dragon');
      await expect(results(page).first()).toContainText('Dragon');
    });
  }

  test('shows three rows while the index is on its way', async ({ page }) => {
    let release: () => void = () => undefined;
    const held = new Promise<void>((resolve) => (release = resolve));
    await page.route('**/search/manifest.json', async (route) => {
      await held;
      await route.continue();
    });
    await visit(page, '/descargas');
    await openPalette(page);
    await searchField(page).fill('dragon');

    await expect(palette(page).locator('mu-skeleton')).toHaveCount(3);
    await expect(searchField(page)).toHaveAttribute('aria-expanded', 'false');
    release();

    await expect(results(page).first()).toContainText('Dragon');
  });
});
