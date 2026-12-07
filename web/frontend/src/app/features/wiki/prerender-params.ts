import { inject } from '@angular/core';
import { WIKI_DATA_LOADER, parseWikiData, type WikiData } from '@data-access/wiki';
import { itemSlug, setSlug } from './domain';

type Params = Record<string, string>[];

/** The first `limit` slugs, or all of them when there is no limit. */
export function limitedSlugs(slugs: readonly string[], limit: string | undefined): Params {
  const count = limit && /^\d+$/.test(limit) ? Number(limit) : slugs.length;
  return slugs.slice(0, count).map((slug) => ({ slug }));
}

/** To be called in an injection context, as `getPrerenderParams` is. */
async function slugParams(
  slugs: (data: WikiData) => string[],
  limit: string | undefined,
): Promise<Params> {
  const loader = inject(WIKI_DATA_LOADER);
  return limitedSlugs(slugs(parseWikiData(await loader.load())), limit);
}

export function itemPrerenderParams(limit: string | undefined): Promise<Params> {
  return slugParams((data) => data.items.map((item) => itemSlug(item)), limit);
}

export function setPrerenderParams(limit: string | undefined): Promise<Params> {
  return slugParams((data) => data.sets.map((set) => setSlug(set)), limit);
}
