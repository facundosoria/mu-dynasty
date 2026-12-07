import MiniSearch from 'minisearch';
import { INDEX_OPTIONS, type IndexedDocument, type SearchType } from './search-documents';
import type { SearchHit } from './search-index.service';

export function buildDocument(
  type: SearchType,
  title: string,
  overrides: Partial<IndexedDocument> = {},
): IndexedDocument {
  const key = title.toLowerCase().replaceAll(' ', '-');
  return {
    id: `${type}:${key}`,
    type,
    title,
    subtitle: type,
    url: `/${type}/${key}`,
    keywords: '',
    ...overrides,
  };
}

export function buildHit(type: SearchType, title: string): SearchHit {
  return { ...buildDocument(type, title), terms: [] };
}

export const DOCUMENTS: readonly IndexedDocument[] = [
  buildDocument('item', 'Dragon Armor', {
    icon: '/img/items/item_8_1_0.png',
    cells: { width: 2, height: 3 },
  }),
  buildDocument('item', 'Black Dragon Armor'),
  ...['Boots', 'Helm', 'Pants', 'Gloves', 'Shield', 'Axe'].map((piece) =>
    buildDocument('item', `Dragon ${piece}`),
  ),
  buildDocument('set', 'Dragon', { keywords: 'set' }),
  buildDocument('ancient', 'Warrior', { keywords: 'set ancient' }),
  buildDocument('news', 'La gran apertura del dragón', { keywords: 'novedades' }),
  buildDocument('page', 'Información del servidor', { url: '/informacion' }),
  buildDocument('page', 'Descargas', { url: '/descargas' }),
];

export function buildIndex(
  documents: readonly IndexedDocument[] = DOCUMENTS,
): MiniSearch<IndexedDocument> {
  const index = new MiniSearch<IndexedDocument>(INDEX_OPTIONS);
  index.addAll(documents);
  return index;
}

/** The index service over the sample documents, without any download. */
export function fakeIndex(load: () => Promise<void> = () => Promise.resolve()) {
  const index = buildIndex();
  return { load, search: (query: string) => index.search(query) as unknown as SearchHit[] };
}
