import type { NewsPage, NewsSummary } from '@data-access/models';

/** What «Cargar más» has on screen after `page` arrives: no note shows up twice. */
export function appendPage(acc: readonly NewsSummary[], page: NewsPage): readonly NewsSummary[] {
  const seen = new Set(acc.map((note) => note.slug));
  return [...acc, ...page.items.filter((note) => !seen.has(note.slug))];
}

export interface SplitNews {
  readonly featured: NewsSummary | null;
  readonly rest: readonly NewsSummary[];
}

/** Takes the first featured note apart from the others. */
export function splitFeatured(items: readonly NewsSummary[]): SplitNews {
  const featured = items.find((note) => note.featured) ?? null;
  return { featured, rest: items.filter((note) => note !== featured) };
}
