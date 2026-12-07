import type { NewsPage } from '../../src/app/data-access/models';
import { consoleProblems } from '../fixtures/console';
import { watchCspViolations, expectNoCspViolations } from '../fixtures/csp';
import {
  answerLiveLaunch,
  apiRequests,
  scrollThrough,
  sectionTitles,
} from '../fixtures/home-blocks';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE, overflowsSideways, watchLayoutShift } from '../fixtures/shell';

const BEFORE = [
  'Qué tiene de especial',
  'Noticias',
  'Preguntas frecuentes',
  'Sumate a la comunidad',
];
const LIVE = [
  'Qué tiene de especial',
  'Noticias',
  'Ranking',
  'Próximo evento',
  'Sumate a la comunidad',
];
const LIVE_ONLY = ['/api/ranking/characters', '/api/ranking/guilds', '/api/events/next'];
const BLOCKS = ['/api/news', '/api/faq', ...LIVE_ONLY];

test.describe('blocks of the home page @w4g', () => {
  test.use({ viewport: DESKTOP });

  test('shows the news and the questions before the opening, and asks nothing of the live server', async ({
    page,
  }) => {
    const problems = consoleProblems(page);
    await watchCspViolations(page);
    const requested = apiRequests(page);

    await page.goto('/', { waitUntil: 'networkidle' });
    await scrollThrough(page);

    expect(await sectionTitles(page)).toEqual(BEFORE);
    const main = page.getByRole('main');
    await expect(main.locator('mu-home-news mu-news-card')).toHaveCount(3);
    const questions = await main.locator('mu-home-faq mu-disclosure').count();
    expect(questions).toBeGreaterThan(0);
    expect(questions).toBeLessThanOrEqual(5);
    await expect(main.getByRole('heading', { level: 1 })).toHaveCount(1);
    await expect(main.locator('mu-home-news').getByRole('heading', { level: 3 })).toHaveCount(3);
    await expect(
      main.locator('mu-home-faq').getByRole('link', { name: 'Ver todas' }),
    ).toHaveAttribute('href', '/informacion#faq');
    expect(requested.filter((path) => LIVE_ONLY.includes(path))).toEqual([]);
    expect(problems).toEqual([]);
    await expectNoCspViolations(page);
  });

  test('shows the news, the ranking and the next event once live, and asks no questions', async ({
    page,
    scenario,
  }) => {
    const problems = consoleProblems(page);
    await scenario('live');
    const requested = apiRequests(page);

    await page.goto('/', { waitUntil: 'networkidle' });
    await scrollThrough(page);

    expect(await sectionTitles(page)).toEqual(LIVE);
    const ranking = page.locator('mu-home-ranking');
    await expect(ranking.getByRole('heading', { level: 3 })).toHaveText(['Personajes', 'Guilds']);
    await expect(ranking.getByRole('list').first().getByRole('listitem')).toHaveCount(5);
    await expect(ranking.getByRole('list').last().getByRole('listitem')).toHaveCount(3);
    const next = page.locator('mu-home-next-event');
    await expect(next.getByRole('link', { name: 'Ver todos los horarios' })).toHaveAttribute(
      'href',
      '/informacion#eventos',
    );
    expect(requested).not.toContain('/api/faq');
    expect(problems).toEqual([]);
  });

  for (const [name, expected] of [
    ['pre-launch', ['/api/faq', '/api/news']],
    ['live', ['/api/events/next', '/api/news', '/api/ranking/characters', '/api/ranking/guilds']],
  ] as const) {
    test(`asks for each block only as it comes near (${name})`, async ({ page, scenario }) => {
      await scenario(name);
      const requested = apiRequests(page);
      const blocks = (): string[] => requested.filter((path) => BLOCKS.includes(path)).sort();

      await page.goto('/', { waitUntil: 'networkidle' });
      const before = [...requested].sort();
      expect(blocks()).toEqual([]);

      await scrollThrough(page);
      await page.waitForLoadState('networkidle');

      expect(blocks()).toEqual(expected);
      test.info().annotations.push({
        type: 'requests',
        description: `before: ${before.join(' ')} | after: ${[...requested].sort().join(' ')}`,
      });
    });
  }

  test('carries the titles of the news in the HTML of the server', async ({ request }) => {
    const cookie = { cookie: 'mu_scenario=pre-launch' };
    const answer = await request.get('/api/news?page=1&size=3', { headers: cookie });
    const { items } = (await answer.json()) as NewsPage;

    const html = await (await request.get('/', { headers: cookie })).text();
    const markup = html.replace(/<(script|style)[^>]*>.*?<\/\1>/gs, '');

    expect(items).toHaveLength(3);
    for (const { title } of items) expect(markup).toContain(title);
    expect(markup).toContain('Preguntas frecuentes');
  });

  test('says what is still missing when there is nothing to show', async ({ page, scenario }) => {
    await scenario('empty');

    await page.goto('/', { waitUntil: 'networkidle' });
    await scrollThrough(page);

    const news = page.locator('mu-home-news');
    await expect(news.getByText('Todavía no hay noticias')).toBeVisible();
    await expect(news.getByRole('link', { name: /Seguinos en Discord/ })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Preguntas frecuentes' })).toHaveCount(0);
  });

  test('says each empty column and leaves the event out once live', async ({ page, scenario }) => {
    await scenario('empty');
    await answerLiveLaunch(page);

    await page.goto('/', { waitUntil: 'networkidle' });
    await scrollThrough(page);

    await expect(page.getByText('Todavía no hay personajes en el ranking')).toBeVisible();
    await expect(page.getByText('Todavía no hay guilds', { exact: true })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Próximo evento' })).toHaveCount(0);
  });

  test('keeps standing when every read fails', async ({ page, scenario }) => {
    await scenario('errors');

    await page.goto('/', { waitUntil: 'networkidle' });
    await scrollThrough(page);

    await expect(page.locator('mu-home-news').getByRole('alert')).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Preguntas frecuentes' })).toHaveCount(0);
    await expect(
      page.locator('mu-hero').getByRole('link', { name: 'Pre-registrarme' }),
    ).toBeVisible();
  });

  test('offers to try each column again when the live server fails', async ({ page, scenario }) => {
    await scenario('errors');
    await answerLiveLaunch(page);

    await page.goto('/', { waitUntil: 'networkidle' });
    await scrollThrough(page);

    const ranking = page.locator('mu-home-ranking');
    await expect(ranking.getByText('No pudimos cargar el ranking')).toHaveCount(2);
    await expect(ranking.getByRole('button', { name: 'Reintentar' })).toHaveCount(2);
    await expect(page.getByRole('heading', { name: 'Próximo evento' })).toHaveCount(0);
  });

  for (const [name, viewport] of [
    ['pre-launch', PHONE],
    ['pre-launch', DESKTOP],
    ['live', PHONE],
    ['live', DESKTOP],
  ] as const) {
    test(`scrolls through without moving what is read at ${String(viewport.width)} px (${name})`, async ({
      page,
      scenario,
      browserName,
    }) => {
      test.skip(browserName !== 'chromium', 'Layout shifts are only reported by Chromium');
      await scenario(name);
      await page.setViewportSize(viewport);
      const shift = await watchLayoutShift(page);

      await page.goto('/', { waitUntil: 'networkidle' });
      await scrollThrough(page);

      expect(await shift()).toBeLessThan(0.05);
    });
  }

  for (const name of ['pre-launch', 'live', 'empty', 'errors'] as const) {
    test(`never scrolls sideways at 320 px with every block (${name})`, async ({
      page,
      scenario,
    }) => {
      await scenario(name);
      await page.setViewportSize({ width: 320, height: 640 });

      await page.goto('/', { waitUntil: 'networkidle' });
      await scrollThrough(page);

      expect(await overflowsSideways(page)).toBe(false);
    });
  }
});
