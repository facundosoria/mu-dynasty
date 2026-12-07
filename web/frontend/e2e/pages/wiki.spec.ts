import type { Locator, Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
// The verbatim copy of the calculations of the old wiki: the oracle of its numbers.
import {
  computeStats,
  initTables,
} from '../../src/app/features/wiki/domain/__legacy__/stats.legacy.js';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { settled } from '../fixtures/settled';
import {
  DRAGON_ARMOR,
  WIKI_SCREENS,
  avoidWebKitTransitionCrash,
  levelSlider,
  openWikiScreen,
  statValues,
  whenHydrated,
} from '../fixtures/wiki';

interface Item {
  readonly id: string;
  readonly kind: string;
  readonly name: string;
}

const data = JSON.parse(readFileSync(resolve('public/wiki/wiki-data.json'), 'utf8')) as {
  readonly tables: Parameters<typeof initTables>[0];
  readonly items: readonly Item[];
};
initTables(data.tables);

/** One item of each kind of the catalog. */
const SAMPLES = [
  ['weapon', '0-3'],
  ['armor', '8-1'],
  ['shield', '6-0'],
  ['gloves', '10-1'],
  ['boots', '11-1'],
  ['wing', '12-0'],
  ['ring', '13-8'],
  ['pendant', '13-12'],
  ['transformation', '13-10'],
  ['orb', '12-7'],
] as const;

function itemOf(id: string): Item {
  const item = data.items.find((candidate) => candidate.id === id);
  if (!item) throw new Error(`No item ${id}`);
  return item;
}

/** What the old wiki showed for an item, as numbers. */
function oldNumbers(item: Item, level: number, excellent: boolean): number[] {
  const config = { level, excellent, ancient: false, option: 0 };
  return computeStats(item as never, config).map((row) => row.value);
}

/** The numbers of the page: «1.234,5%» is 1234.5. */
async function shownNumbers(page: Page): Promise<number[]> {
  const texts = await statValues(page).allTextContents();
  return texts.map((text) => Number(text.replace(/[.%\s]/g, '').replace(',', '.')));
}

async function noSidewaysScroll(page: Page): Promise<void> {
  const widths = await page.evaluate<[number, number]>(
    '[document.documentElement.scrollWidth, document.documentElement.clientWidth]',
  );
  expect(widths[0]).toBeLessThanOrEqual(widths[1]);
}

const options = (page: Page, name: string): Locator => page.getByRole('button', { name });

test.describe('wiki @w5b', () => {
  // Wide screens: the filters of a phone live in a drawer, which has its own test.
  const WIDE = { width: 1280, height: 800 };

  test('goes from the catalog to a card, to +15 with the keyboard and to the comparator', async ({
    page,
    browserName,
  }) => {
    const problems = consoleProblems(page);
    await page.setViewportSize(WIDE);
    await avoidWebKitTransitionCrash(page, browserName);
    await openWikiScreen(page, '/wiki');

    await page.getByRole('complementary').getByRole('button', { name: 'Dark Knight' }).click();
    await page.keyboard.press('Tab');
    await page.locator('body').press('/');
    await expect(page.getByRole('searchbox')).toBeFocused();
    await page.keyboard.type('dragon armor');
    await expect(page).toHaveURL(/clase=dk/);
    await expect(page).toHaveURL(/q=dragon/);
    await page.getByRole('link', { name: 'Dragon Armor' }).first().click();

    await expect(page.getByRole('heading', { level: 1, name: 'Dragon Armor' })).toBeVisible();
    await expect(page).toHaveTitle('Dragon Armor · MU Dynasty');
    await page.locator('body').press('ArrowRight');
    await expect(levelSlider(page)).toHaveValue('1');
    await levelSlider(page).press('End');
    await expect(page).toHaveURL(/nivel=15/);
    await options(page, 'Excellent').press('Enter');
    await expect(page).toHaveURL(/exc=true/);
    await expect(page.getByRole('heading', { level: 1 })).toHaveAttribute(
      'data-quality',
      'excellent',
    );
    await page.getByRole('link', { name: 'Comparar el set' }).click();

    await expect(page).toHaveURL('/wiki/sets/dragon-1?nivel=15');
    await expect(page.getByRole('heading', { level: 1, name: 'Set Dragon' })).toBeVisible();
    expect(problems).toEqual([]);
  });

  for (const [kind, id] of SAMPLES) {
    test(`shows the numbers of the old wiki for a ${kind}`, async ({ page }) => {
      const item = itemOf(id);
      expect(item.kind).toBe(kind);
      const cases =
        kind === 'orb'
          ? [[0, false] as const]
          : [0, 9, 15].flatMap((level) => [[level, false] as const, [level, true] as const]);

      for (const [level, excellent] of cases) {
        const query = `?nivel=${String(level)}${excellent ? '&exc=true' : ''}`;
        await openWikiScreen(page, `/wiki/items/${id}${query}`);

        await expect
          .poll(() => shownNumbers(page), { message: `${item.name} ${query}` })
          .toEqual(oldNumbers(item, level, excellent));
      }
    });
  }

  test('has the item in the HTML, without any script', async ({ browser, baseURL }) => {
    const context = await browser.newContext({ javaScriptEnabled: false, baseURL: baseURL ?? '' });
    const page = await context.newPage();

    const response = await page.goto(DRAGON_ARMOR);

    expect(response?.status()).toBe(200);
    await expect(page.getByRole('heading', { level: 1, name: 'Dragon Armor' })).toBeVisible();
    expect(await shownNumbers(page)).toEqual(oldNumbers(itemOf('8-1'), 0, false));
    await expect(page.locator('meta[name="description"]')).toHaveAttribute(
      'content',
      /Dragon Armor: armadura de tier 3 .*Defensa 37 a \+0/,
    );
    await expect(page.locator('link[rel="canonical"]')).toHaveAttribute(
      'href',
      new RegExp(`${DRAGON_ARMOR}$`),
    );
    await context.close();
  });

  for (const path of [DRAGON_ARMOR, '/wiki/items/katache-0-3?nivel=15&exc=true']) {
    test(`does not move while the data arrives at ${path}`, async ({ page, browserName }) => {
      const problems = consoleProblems(page);
      await page.addInitScript(`
        window.__shift = 0;
        if (PerformanceObserver.supportedEntryTypes.includes('layout-shift')) {
          new PerformanceObserver((list) => {
            for (const entry of list.getEntries()) {
              if (!entry.hadRecentInput) window.__shift += entry.value;
            }
          }).observe({ type: 'layout-shift', buffered: true });
        }
      `);
      await page.route('**/wiki/wiki-data.json', async (route) => {
        await new Promise((done) => setTimeout(done, 800));
        await route.continue();
      });

      await openWikiScreen(page, path);
      await page.evaluate('document.fonts.ready');

      // Only Chromium reports layout shifts; the console is checked everywhere.
      if (browserName === 'chromium') {
        expect(await page.evaluate<number>('window.__shift')).toBeLessThan(0.02);
      }
      expect(problems).toEqual([]);
    });
  }

  for (const [hash, path] of [
    ['cat', '/wiki'],
    ['item', '/wiki'],
    ['sets', '/wiki/sets'],
    ['anc', '/wiki/ancient'],
    ['curve', '/wiki/refinamiento'],
  ] as const) {
    test(`moves the old address #/${hash} without leaving it in the history`, async ({
      page,
      browserName,
    }) => {
      await avoidWebKitTransitionCrash(page, browserName);
      // Left before it has started, WebKit cancels what the page was importing and the router
      // rewrites its entry of the history to `/`: going back would not return to it.
      await page.goto('/no-existe', { waitUntil: 'networkidle' });

      await page.goto(`/wiki#/${hash}`);
      await expect(page).toHaveURL(path);
      await page.goBack();

      await expect(page).toHaveURL('/no-existe');
    });
  }

  test('opens exactly the view a link describes', async ({ page }) => {
    await page.setViewportSize(WIDE);
    await openWikiScreen(page, '/wiki?clase=dk&tipo=Armadura&filtro=level380&grupo=set&q=dragon');
    const side = page.getByRole('complementary', { name: 'Filtros' });
    for (const name of ['Dark Knight', 'Armadura', 'Nivel 380']) {
      await expect(side.getByRole('button', { name })).toHaveAttribute('aria-pressed', 'true');
    }
    await expect(page.getByRole('searchbox')).toHaveValue('dragon');
    await expect(page.getByRole('combobox', { name: 'Agrupar por' })).toHaveValue('set');

    await openWikiScreen(page, `${DRAGON_ARMOR}?nivel=11&exc=true&anc=true&op=3`);
    await expect(levelSlider(page)).toHaveValue('11');
    await expect(options(page, 'Excellent')).toHaveAttribute('aria-pressed', 'true');
    await expect(options(page, 'Ancient')).toHaveAttribute('aria-pressed', 'true');
    await expect(options(page, 'Opción +3')).toBeVisible();

    await openWikiScreen(page, '/wiki/sets/bronze-0?nivel=12');
    await expect(page.getByRole('slider', { name: 'Nivel del set' })).toHaveValue('12');
    await expect(page.getByRole('combobox', { name: 'Set' })).toHaveValue('0');
  });

  test('runs the whole simulator from the keyboard', async ({ page }) => {
    await openWikiScreen(page, DRAGON_ARMOR);

    await levelSlider(page).focus();
    await page.keyboard.press('ArrowRight');
    await expect(levelSlider(page)).toHaveValue('1');
    await page.keyboard.press('Tab');
    await expect(options(page, 'Excellent')).toBeFocused();
    await page.keyboard.press('Space');
    await page.keyboard.press('Tab');
    await page.keyboard.press('Space');
    await page.keyboard.press('Tab');
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/nivel=1&exc=true&anc=true&op=1/);

    await page
      .getByRole('region', { name: 'Tabla de niveles' })
      .getByRole('button', { name: '+13' })
      .press('Enter');
    await expect(levelSlider(page)).toHaveValue('13');
    await page.keyboard.press('ArrowLeft');
    await expect(levelSlider(page)).toHaveValue('12');
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    for (const { name, path } of WIKI_SCREENS) {
      test(`does not scroll sideways on the ${name}`, async ({ page }) => {
        await openWikiScreen(page, path);

        await noSidewaysScroll(page);
      });
    }

    test('keeps the filters in a drawer', async ({ page }) => {
      await openWikiScreen(page, '/wiki');
      await expect(page.getByRole('complementary', { name: 'Filtros' })).toBeHidden();

      await options(page, 'Filtros (0)').click();
      const drawer = page.getByRole('dialog', { name: 'Filtros' });
      await drawer.getByRole('button', { name: 'Fairy Elf' }).click();
      await drawer.getByRole('button', { name: 'Cerrar' }).click();

      await expect(page).toHaveURL(/clase=elf/);
      await expect(options(page, 'Filtros (1)')).toBeVisible();
      await noSidewaysScroll(page);
    });

    test('keeps the simulator at the bottom, with targets for a thumb', async ({ page }) => {
      await openWikiScreen(page, DRAGON_ARMOR);
      const simulator = page.getByRole('group', { name: 'Simulador' });
      const before = await simulator.boundingBox();

      await page.evaluate('scrollTo(0, 600)');
      await expect.poll(() => page.evaluate<number>('scrollY')).toBeGreaterThan(300);
      const after = await simulator.boundingBox();

      expect(after?.y).toBe(before?.y);
      // «Back to top», two screens down, floats over the simulator, not on it.
      await page.evaluate('scrollTo(0, 2400)');
      const up = await page.locator('mu-back-to-top button').boundingBox();
      expect((up?.y ?? 0) + (up?.height ?? 0)).toBeLessThanOrEqual(after?.y ?? 0);
      expect((after?.y ?? 0) + (after?.height ?? 0)).toBeLessThanOrEqual(844);
      expect(after?.height).toBeLessThan(220);
      for (const target of await simulator.getByRole('button').all()) {
        expect((await target.boundingBox())?.height).toBeGreaterThanOrEqual(44);
      }
    });
  });

  test('answers 404 for what does not exist, and moves another name to the canonical one', async ({
    page,
    request,
  }) => {
    for (const path of ['/wiki/items/nada-99-99', '/wiki/sets/nada-999']) {
      expect((await request.get(path)).status(), path).toBe(404);
    }
    const moved = await request.get('/wiki/items/otro-nombre-8-1', { maxRedirects: 0 });
    expect([moved.status(), moved.headers()['location']]).toEqual([302, DRAGON_ARMOR]);

    await page.goto('/wiki/items/nada-99-99');
    await expect(page.getByRole('heading', { level: 1, name: 'Item no encontrado' })).toBeVisible();
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', 'noindex');
  });

  test('keeps the page and offers to retry when the data cannot be loaded', async ({ page }) => {
    let broken = true;
    await page.route('**/wiki/wiki-data.json', (route) =>
      broken ? route.fulfill({ status: 500, body: '' }) : route.continue(),
    );

    await page.goto(DRAGON_ARMOR);

    await expect(page.locator('mu-error-state')).toContainText('No pudimos cargar la wiki');
    await expect(page.getByRole('heading', { level: 1, name: 'Dragon Armor' })).toBeVisible();
    broken = false;
    await page.getByRole('button', { name: 'Reintentar' }).click();

    await expect(page.locator('mu-error-state')).toBeHidden();
    await whenHydrated(page);
    await levelSlider(page).press('End');
    await expect(page).toHaveURL(/nivel=15/);
  });

  for (const [path, heading] of [
    [DRAGON_ARMOR, 'Dragon Armor'],
    ['/wiki', 'Wiki de items'],
  ] as const) {
    // An event on what is not hydrated yet would hydrate it, here without data.
    test(`keeps ${path} whatever happens on it while the data cannot be loaded`, async ({
      page,
    }) => {
      await page.setViewportSize({ width: 1280, height: 800 });
      await page.route('**/wiki/wiki-data.json', (route) =>
        route.fulfill({ status: 500, body: '' }),
      );
      await page.route('**/img/items/**', (route) => route.fulfill({ status: 404, body: '' }));
      await page.goto(path, { waitUntil: 'networkidle' });
      await expect(page.locator('mu-error-state')).toBeVisible();

      await page.getByRole('heading', { level: 1 }).click();
      await page.locator('mu-wiki-screen button:visible').last().click({ force: true });
      await page.evaluate('scrollTo(0, document.documentElement.scrollHeight)');
      // What would hydrate does so within a few frames.
      await settled(page);

      await expect(page.getByRole('heading', { level: 1, name: heading })).toHaveCount(1);
      await expect(page.locator('mu-error-state')).toHaveCount(1);
    });
  }
});
