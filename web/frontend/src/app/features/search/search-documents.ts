// What the index holds and how it is read. The build script writes it with these options and
// the palette loads it with the same ones: MiniSearch needs both to agree.
import { slugify } from '@shared/util';
import type { Options } from 'minisearch';

export const SEARCH_TYPES = ['item', 'set', 'ancient', 'news', 'page'] as const;
export type SearchType = (typeof SEARCH_TYPES)[number];

/** What a result shows, and nothing else. */
export interface SearchDocument {
  readonly id: string;
  readonly type: SearchType;
  readonly title: string;
  readonly subtitle: string;
  /** A path of the site, with its fragment when it points at a part of a page. */
  readonly url: string;
  /** The icon of an item at +0. */
  readonly icon?: string;
  /** The inventory cells of an item, which give its icon its proportion. */
  readonly cells?: { readonly width: number; readonly height: number };
}

/** A document before it is indexed: the keywords are searched but never shown. */
export interface IndexedDocument extends SearchDocument {
  readonly keywords: string;
}

export const SEARCH_DIRECTORY = '/search';
export const MANIFEST_FILE = 'manifest.json';

export interface SearchManifest {
  readonly index: string;
  readonly documents: number;
}

/** Lower case and without accents, as the slugs; a term with nothing left is dropped. */
export function normalizeTerm(term: string): string | null {
  return slugify(term) || null;
}

export const INDEX_OPTIONS = {
  fields: ['title', 'keywords'],
  storeFields: ['type', 'title', 'subtitle', 'url', 'icon', 'cells'],
  processTerm: normalizeTerm,
  searchOptions: {
    boost: { title: 3, keywords: 1 },
    prefix: true,
    fuzzy: 0.2,
    // Every word counts: «dragon armor» is not every armor there is.
    combineWith: 'AND',
  },
} satisfies Options<IndexedDocument>;
