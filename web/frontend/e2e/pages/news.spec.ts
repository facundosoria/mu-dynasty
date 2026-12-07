/// <reference lib="dom" />
import type { Page, Route } from '@playwright/test';
import { manyNews, pageOfNews } from '../../mocks/fixtures/news';
import type { NewsCategory } from '../../src/app/data-access/models';
import { buildProblemDetail } from '../../src/testing/factories';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { APP_URL } from '../fixtures/servers';

const REFINING = '/noticias/como-se-refina-en-mu-dynasty';
const FEATURED = 'Anunciamos la gran apertura';

const cards = (page: Page) => page.getByRole('main').locator('mu-news-card');
const featured = (page: Page) => page.locator('mu-news-card[data-variant="featured"]');
const chip = (page: Page, name: string) =>
  page.getByRole('group', { name: 'Filtrar por categoría' }).getByRole('button', { name });

/** Keeps count of the documents the browser loads after the first one. */
function loads(page: Page): { readonly count: number } {
  const seen = { count: 0 };
  page.on('load', () => seen.count++);
  return seen;
}

function paramsOf(route: Route) {
  const query = new URL(route.request().url()).searchParams;
  const category = query.get('category') as NewsCategory | null;
  return {
    ...(category && { category }),
    page: Number(query.get('page')),
    size: Number(query.get('size')),
  };
}

/**
 * Answers the news the browser asks for with thirty clones. The first page of a visit comes
 * from the server, so the tests start filtered and then ask for all of them.
 */
async function serveThirty(page: Page, fails: (pageNumber: number) => boolean = () => false) {
  const news = manyNews(30);
  await page.route('**/api/news?**', async (route) => {
    const params = paramsOf(route);
    if (fails(params.page)) {
      await route.fulfill({
        status: 500,
        contentType: 'application/problem+json',
        body: JSON.stringify(buildProblemDetail()),
      });
      return;
    }
    await route.fulfill({ json: pageOfNews(news, params) });
  });
  await page.goto('/noticias?categoria=parches', { waitUntil: 'networkidle' });
  await chip(page, 'Todas').click();
  await expect(cards(page)).toHaveCount(12);
}

test.describe('news listing @w4b', () => {
  test('shows the featured note and seven cards, rendered on the server', async ({ request }) => {
    const response = await request.get('/noticias');
    const html = await response.text();

    expect(response.status()).toBe(200);
    expect(html.match(/<mu-news-card [^>]*data-variant="featured"/g)).toHaveLength(1);
    expect(html.match(/<mu-news-card [^>]*data-variant="default"/g)).toHaveLength(7);
    expect(html).toContain(`<title>Noticias · MU Dynasty</title>`);
    expect(html).toContain(
      'content="Novedades, eventos, mantenimientos y parches de MU Dynasty · Reforge."',
    );
  });

  test('shows them in the browser without errors', async ({ page }) => {
    const problems = consoleProblems(page);

    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1, name: 'Noticias' })).toBeVisible();
    await expect(featured(page)).toContainText(FEATURED);
    await expect(cards(page)).toHaveCount(8);
    await expect(page.getByRole('button', { name: 'Cargar más noticias' })).toHaveCount(0);
    expect(problems).toEqual([]);
  });

  test('keeps the category in the URL, and across a reload', async ({ page }) => {
    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await chip(page, 'Eventos').click();

    await expect(page).toHaveURL(/\?categoria=eventos$/);
    await expect(cards(page)).toHaveCount(2);
    await expect(cards(page).locator('mu-news-category')).toHaveText(['Eventos', 'Eventos']);

    await page.reload({ waitUntil: 'networkidle' });

    await expect(chip(page, 'Eventos')).toHaveAttribute('aria-pressed', 'true');
    await expect(cards(page)).toHaveCount(2);

    await chip(page, 'Todas').click();

    await expect(page).toHaveURL(/\/noticias$/);
    await expect(cards(page)).toHaveCount(8);
  });

  test('adds twelve more without repeating or losing the place', async ({ page }) => {
    await serveThirty(page);
    const more = page.getByRole('button', { name: 'Cargar más noticias' });
    await more.scrollIntoViewIfNeeded();
    const before = await page.evaluate(() => window.scrollY);

    // Pressed without the scroll Playwright does by itself before a click.
    await more.dispatchEvent('click');

    await expect(cards(page)).toHaveCount(24);
    await expect(page.getByText('Se cargaron 12 noticias más')).toBeAttached();
    expect(await page.evaluate(() => window.scrollY)).toBeGreaterThanOrEqual(before);
    expect(page.url()).toBe(`${APP_URL}/noticias`);

    await more.click();

    await expect(cards(page)).toHaveCount(30);
    await expect(more).toHaveCount(0);
    const targets = await cards(page)
      .getByRole('link')
      .evaluateAll((links) => links.map((link) => link.getAttribute('href')));
    expect(new Set(targets).size).toBe(30);
  });

  test('keeps what it has when more cannot be loaded, and retries', async ({ page }) => {
    let broken = true;
    await serveThirty(page, (pageNumber) => pageNumber === 2 && broken);

    await page.getByRole('button', { name: 'Cargar más noticias' }).click();

    const alert = page.getByRole('alert').filter({ hasText: 'No pudimos cargar más noticias' });
    await expect(alert).toBeVisible();
    await expect(cards(page)).toHaveCount(12);

    broken = false;
    await alert.getByRole('button', { name: 'Reintentar' }).click();

    await expect(cards(page)).toHaveCount(24);
    await expect(alert).toHaveCount(0);
  });

  test('leaves the focus on the filter that was pressed', async ({ page }) => {
    await page.goto('/noticias', { waitUntil: 'networkidle' });
    const events = chip(page, 'Eventos');
    await events.focus();

    await page.keyboard.press('Enter');

    await expect(cards(page)).toHaveCount(2);
    await expect(events).toBeFocused();
    await expect(events).toBeInViewport();
  });

  test('opens a note from anywhere on its card without loading again', async ({ page }) => {
    await page.goto('/noticias', { waitUntil: 'networkidle' });
    const reloads = loads(page);

    // The link of the title covers the card: a click on the picture lands on it.
    const cover = await featured(page).locator('mu-news-cover').boundingBox();
    if (!cover) throw new Error('The card was not drawn');
    await page.mouse.click(cover.x + cover.width / 2, cover.y + cover.height / 2);

    await expect(page.getByRole('heading', { level: 1, name: FEATURED })).toBeVisible();
    expect(reloads.count).toBe(0);
  });

  for (const width of [320, 390, 1440]) {
    test(`has no horizontal scroll at ${String(width)} px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      for (const path of ['/noticias', REFINING, '/noticias/notas-del-parche-de-ejemplo']) {
        await page.goto(path, { waitUntil: 'networkidle' });

        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      }
    });
  }

  test('puts the featured card in a row or a column by the room it has', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto('/_kit', { waitUntil: 'networkidle' });
    const section = page.locator('#noticias mu-news-card[data-variant="featured"]');
    const boxes = async (card: number) => {
      const cover = await section.nth(card).locator('mu-news-cover').boundingBox();
      const title = await section.nth(card).getByRole('heading').boundingBox();
      if (!cover || !title) throw new Error('The card was not drawn');
      return { cover, title };
    };

    const wide = await boxes(0);
    const narrow = await boxes(1);

    expect((await section.nth(1).boundingBox())?.width).toBeLessThanOrEqual(400);
    expect(wide.cover.x + wide.cover.width).toBeLessThanOrEqual(wide.title.x);
    expect(narrow.cover.y + narrow.cover.height).toBeLessThanOrEqual(narrow.title.y);
  });
});

test.describe('news article @w4b', () => {
  test('renders the Markdown of the note and follows its item link', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto(REFINING, { waitUntil: 'networkidle' });
    const body = page.locator('mu-rich-text');
    await expect(
      body.getByRole('heading', { level: 2, name: 'Por qué importa el tier' }),
    ).toBeVisible();
    await expect(body.getByRole('listitem')).toHaveCount(3);
    await expect(body.locator('aside.tip')).toContainText('Definí primero');
    expect(problems).toEqual([]);
    const reloads = loads(page);

    await body.getByRole('link', { name: 'Dragon Armor' }).click();

    await expect(page).toHaveURL(/\/wiki\/items\/dragon-armor-8-1$/);
    expect(reloads.count).toBe(0);
  });

  test('carries its structured data and share image in the server HTML', async ({ request }) => {
    const response = await request.get('/noticias/anunciamos-la-gran-apertura');
    const html = await response.text();
    const cover = `${APP_URL}/img/news/gran-apertura.avif`;
    const json = /<script [^>]*type="application\/ld\+json"[^>]*>(.*?)<\/script>/s.exec(html)?.[1];

    expect(response.status()).toBe(200);
    expect(JSON.parse(json ?? 'null')).toMatchObject({
      '@type': 'NewsArticle',
      headline: FEATURED,
      datePublished: '2026-12-01T15:00:00Z',
      image: [cover],
      publisher: { '@type': 'Organization', name: 'MU Dynasty' },
    });
    expect(html).toContain(`<meta property="og:title" content="${FEATURED} · MU Dynasty">`);
    expect(html).toContain(`<meta property="og:image" content="${cover}">`);
    expect(html).toContain(
      `<link data-mu-head="" rel="canonical" href="${APP_URL}/noticias/anunciamos-la-gran-apertura">`,
    );
  });

  test('answers 404 on the server for a note that does not exist', async ({ request }) => {
    const response = await request.get('/noticias/no-existe');
    const html = await response.text();

    expect(response.status()).toBe(404);
    expect(html).toContain('Esa noticia no existe o se quitó.');
    expect(html).toContain('Ver todas las noticias');
    expect(html).toContain('noindex');
  });

  test('leaves the missing page for the listing', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto('/noticias/no-existe', { waitUntil: 'networkidle' });
    await expect(page.getByText('Esa noticia no existe o se quitó.')).toBeVisible();

    await page.getByRole('link', { name: 'Ver todas las noticias' }).click();

    await expect(cards(page)).toHaveCount(8);
    await expect(page.locator('meta[name="robots"]')).toHaveCount(0);
    expect(problems).toEqual([]);
  });

  test('has its related notes ahead of the focus without any scroll', async ({ page }) => {
    await page.goto(REFINING, { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { name: 'Notas relacionadas' })).toBeAttached();
    expect(await page.evaluate(() => window.scrollY)).toBe(0);
  });

  test('lists related notes once they come into view, and goes to one', async ({ page }) => {
    await page.goto(REFINING, { waitUntil: 'networkidle' });
    await page.getByRole('link', { name: 'Volver a noticias' }).scrollIntoViewIfNeeded();
    const related = page.getByRole('heading', { level: 2, name: 'Notas relacionadas' });
    await expect(related).toBeVisible();
    await expect(cards(page)).toHaveCount(3);

    await cards(page).first().getByRole('link').click();

    await expect(page.getByRole('heading', { level: 1, name: FEATURED })).toBeVisible();
    await expect(page).toHaveTitle(`${FEATURED} · MU Dynasty`);
  });

  test('copies the canonical address and says so', async ({ page }) => {
    // Written as text: it replaces a browser API before the page runs.
    await page.addInitScript(`
      window.copied = [];
      Object.defineProperty(navigator, 'clipboard', {
        value: { writeText: (text) => { window.copied.push(text); return Promise.resolve(); } },
      });
    `);
    await page.goto(`${REFINING}?utm=x`, { waitUntil: 'networkidle' });

    await page.getByRole('button', { name: 'Copiar enlace' }).click();

    expect(await page.evaluate('window.copied')).toEqual([`${APP_URL}${REFINING}`]);
    await expect(page.getByText('Enlace copiado', { exact: true })).toBeVisible();

    await page.getByRole('button', { name: 'Discord', exact: true }).click();
    await page.locator('mu-toast-outlet').getByRole('button', { name: 'Cerrar aviso' }).click();

    await expect(page.getByText('Enlace copiado: pegalo en Discord')).toBeVisible();
    expect(await page.evaluate('window.copied.length')).toBe(2);
  });
});

test.describe('news in other situations @w4b', () => {
  test('sends to Discord when there is no news', async ({ page, scenario, request }) => {
    await scenario('empty');
    const site = (await (
      await request.get('/api/site', { headers: { cookie: 'mu_scenario=empty' } })
    ).json()) as { community: { discordUrl: string } };

    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await expect(page.getByText('Todavía no hay noticias')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Seguinos en Discord' })).toHaveAttribute(
      'href',
      site.community.discordUrl,
    );
  });

  test('offers every note when a category has none', async ({ page, scenario }) => {
    await scenario('empty');
    await page.goto('/noticias?categoria=eventos', { waitUntil: 'networkidle' });
    await expect(page.getByText('No hay noticias en esta categoría')).toBeVisible();

    await page.getByRole('button', { name: 'Ver todas' }).click();

    await expect(page).toHaveURL(/\/noticias$/);
    await expect(page.getByText('Todavía no hay noticias')).toBeVisible();
  });

  for (const path of ['/noticias', REFINING]) {
    test(`shows the error of ${path} and offers to retry`, async ({ page, scenario }) => {
      await scenario('errors');

      await page.goto(path, { waitUntil: 'networkidle' });

      await expect(page.getByRole('main').getByRole('alert')).toContainText('Código de soporte');
      await expect(page.getByRole('button', { name: 'Reintentar' })).toBeVisible();
    });

    test(`says there is no connection on ${path}`, async ({ page, scenario }) => {
      await scenario('network-down');

      await page.goto(path, { waitUntil: 'networkidle' });

      await expect(page.getByRole('main')).toContainText('Sin conexión');
    });
  }

  test('shows the shape of the listing while a slow answer arrives', async ({ page, scenario }) => {
    await scenario('slow');
    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await chip(page, 'Eventos').click();

    await expect(page.locator('mu-news-card-skeleton')).toHaveCount(2);
    await expect(cards(page)).toHaveCount(2, { timeout: 10_000 });
    await expect(page.locator('mu-news-card-skeleton')).toHaveCount(0);
  });

  test('shows the shape of a note while a slow answer arrives', async ({ page, scenario }) => {
    await scenario('slow');
    await page.goto('/noticias', { waitUntil: 'networkidle' });

    await featured(page).getByRole('link').click();

    await expect(
      page.getByRole('status').filter({ hasText: 'Cargando la noticia' }),
    ).toBeAttached();
    // The shell focuses the heading before the data arrives; the same one gets the title.
    const heading = page.getByRole('heading', { level: 1 });
    await expect(heading).toBeFocused();
    await expect(heading).toHaveText(FEATURED, { timeout: 10_000 });
    await expect(heading).toBeFocused();
  });
});
