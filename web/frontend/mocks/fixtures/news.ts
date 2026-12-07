import type {
  ListNewsParams,
  NewsArticle,
  NewsPage,
  NewsSummary,
} from '../../src/app/data-access/models';
import { loadNews, summaryOf } from '../content';

const HOUR_MS = 3_600_000;

let articles: readonly NewsArticle[] | undefined;

/** The notes of `web/content/noticias`, newest first, read once. */
export function newsArticles(): readonly NewsArticle[] {
  articles ??= loadNews();
  return articles;
}

export function newsSummaries(): readonly NewsSummary[] {
  return newsArticles().map(summaryOf);
}

export function newsArticle(slug: string): NewsArticle | undefined {
  return newsArticles().find((article) => article.slug === slug);
}

/**
 * `count` notes cloned from the real ones, with numbered slugs and one hour between them; only
 * the first is featured. Only the tests use it, to have more than one page.
 */
export function manyNews(count: number): readonly NewsSummary[] {
  const originals = newsSummaries();
  const newest = Date.parse(originals[0]?.publishedAt ?? '');
  const rounds = Math.ceil(count / originals.length);
  const clones = Array.from({ length: rounds }, () => originals).flat();
  return clones.slice(0, count).map((original, index) => {
    const number = String(index + 1);
    return {
      ...original,
      slug: `${original.slug}-${number}`,
      title: `${original.title} ${number}`,
      publishedAt: new Date(newest - index * HOUR_MS).toISOString(),
      featured: index === 0,
    };
  });
}

/** One page of a list that is already newest first; the featured note leads the first one. */
export function pageOfNews(
  news: readonly NewsSummary[],
  { category, page = 1, size = 12 }: ListNewsParams,
): NewsPage {
  const matching = category ? news.filter((note) => note.category === category) : news;
  let items = matching.slice((page - 1) * size, page * size);
  const featured = page === 1 ? items.find((note) => note.featured) : undefined;
  if (featured) items = [featured, ...items.filter((note) => note !== featured)];
  return {
    page,
    size,
    totalItems: matching.length,
    totalPages: Math.ceil(matching.length / size),
    items: [...items],
  };
}
