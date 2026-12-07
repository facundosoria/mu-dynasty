import { readFileSync } from 'node:fs';
import type { Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import type {
  NewsArticle,
  NewsPage,
  ValidationProblemDetail,
} from '../../src/app/data-access/models';
import { createMockApp } from '../app';
import { manyNews, newsArticles, newsSummaries, pageOfNews } from '../fixtures/news';
import type { ScenarioName } from '../scenario';

const FEATURED = 'anunciamos-la-gran-apertura';

let server: Server;
let origin = '';

beforeAll(async () => {
  server = createMockApp().listen(0);
  await new Promise((resolve) => server.once('listening', resolve));
  origin = `http://127.0.0.1:${String((server.address() as AddressInfo).port)}/api`;
});

afterAll(() => {
  server.closeAllConnections();
  server.close();
});

function get(path: string, scenario: ScenarioName = 'pre-launch'): Promise<Response> {
  return fetch(origin + path, { headers: { cookie: `mu_scenario=${scenario}` } });
}

async function page(query = ''): Promise<NewsPage> {
  return (await (await get(`/news${query}`)).json()) as NewsPage;
}

describe('listNews', () => {
  it('lists the eight notes from the newest, the featured one first', async () => {
    const { items, ...meta } = await page();
    const dates = items.map((note) => note.publishedAt);

    expect(meta).toEqual({ page: 1, size: 12, totalItems: 8, totalPages: 1 });
    expect(items[0]?.slug).toBe(FEATURED);
    expect(dates).toEqual([...dates].sort().reverse());
    expect(items[0]).not.toHaveProperty('bodyHtml');
  });

  it('filters by category', async () => {
    const { items, totalItems } = await page('?category=eventos');

    expect(totalItems).toBe(2);
    expect(items.map((note) => note.category)).toEqual(['eventos', 'eventos']);
  });

  it('pages for real, and a page past the last one is empty', async () => {
    const second = await page('?page=2&size=3');
    const beyond = await page('?page=9&size=3');

    expect(second).toMatchObject({ page: 2, size: 3, totalItems: 8, totalPages: 3 });
    expect(second.items.map((note) => note.slug)).toEqual(
      newsSummaries()
        .slice(3, 6)
        .map((note) => note.slug),
    );
    expect(beyond).toMatchObject({ items: [], totalItems: 8, totalPages: 3 });
  });

  it.each([
    ['?size=25', 'size', 'range'],
    ['?size=0', 'size', 'range'],
    ['?size=doce', 'size', 'range'],
    ['?page=0', 'page', 'range'],
    ['?category=chismes', 'category', 'format'],
  ])('answers 400 to %s', async (query, field, code) => {
    const response = await get(`/news${query}`);
    const problem = (await response.json()) as ValidationProblemDetail;

    expect(response.status).toBe(400);
    expect(response.headers.get('content-type')).toContain('application/problem+json');
    expect(problem).toMatchObject({ status: 400, code: 'validation', instance: '/api/news' });
    expect(problem.errors).toEqual([expect.objectContaining({ field, code })]);
  });

  it('has no news in the empty scenario', async () => {
    const body: unknown = await (await get('/news', 'empty')).json();

    expect(body).toEqual({ page: 1, size: 12, totalItems: 0, totalPages: 0, items: [] });
  });
});

describe('getNewsArticle', () => {
  it('answers a note with up to three others of its category', async () => {
    const response = await get('/news/como-se-refina-en-mu-dynasty');
    const article = (await response.json()) as NewsArticle;

    expect(article.related).toHaveLength(3);
    for (const related of article.related) {
      expect(related.category).toBe(article.category);
      expect(related.slug).not.toBe(article.slug);
    }
  });

  it('answers 404 with a problem for a note that does not exist', async () => {
    const response = await get('/news/no-existe');

    expect(response.status).toBe(404);
    expect(response.headers.get('content-type')).toContain('application/problem+json');
    expect(await response.json()).toMatchObject({
      status: 404,
      code: 'not-found',
      instance: '/api/news/no-existe',
    });
  });
});

describe('manyNews', () => {
  it('numbers its clones and keeps one featured note', () => {
    const news = manyNews(30);

    expect(new Set(news.map((note) => note.slug)).size).toBe(30);
    expect(news.filter((note) => note.featured)).toHaveLength(1);
    expect(pageOfNews(news, { page: 3 })).toMatchObject({ totalPages: 3, totalItems: 30 });
    expect(pageOfNews(news, { page: 3 }).items).toHaveLength(6);
  });

  it('brings a featured note that is not the newest of its page to the front', () => {
    const [first, second, third] = manyNews(3);
    if (!first || !second || !third) throw new Error('Three notes were asked for');

    const { items } = pageOfNews([second, third, first], {});

    expect(items.map((note) => note.slug)).toEqual([first.slug, second.slug, third.slug]);
  });
});

/** The rules of the sample content (W4b): its length and the elements of 04-contrato.md §6. */
describe('sample news', () => {
  const html = newsArticles()
    .map((article) => article.bodyHtml)
    .join('\n');

  it.each([
    ['headings', /<h2 id="/],
    ['unordered lists', /<ul>/],
    ['ordered lists', /<ol>/],
    ['a table', /<table>/],
    ['an image', /<img src="\/img\/news\//],
    ['a note', /<aside class="note">/],
    ['a warning', /<aside class="warning">/],
    ['a tip', /<aside class="tip">/],
    ['an external link', /<a href="https:\/\/[^"]+" rel="noopener noreferrer" target="_blank">/],
    ['an item link', /<a href="\/wiki\/items\/dragon-armor-8-1">/],
  ])('use %s between them', (_element, pattern) => {
    expect(html).toMatch(pattern);
  });

  it.each(newsArticles().map((article) => [article.slug, article] as const))(
    'give %s between 150 and 400 words',
    (_slug, article) => {
      const words = article.bodyHtml
        .replace(/<[^>]+>/g, ' ')
        .split(/\s+/)
        .filter((word) => /[\p{L}\p{N}]/u.test(word));

      expect(words.length).toBeGreaterThanOrEqual(150);
      expect(words.length).toBeLessThanOrEqual(400);
    },
  );

  it('point their four covers at AVIF files of the site', () => {
    const covers = newsArticles().flatMap((article) => article.cover?.src ?? []);

    expect(covers).toHaveLength(4);
    for (const cover of covers) {
      const file = readFileSync(new URL(`../../public${cover}`, import.meta.url));
      expect(file.subarray(4, 12).toString('latin1')).toBe('ftypavif');
    }
  });
});
