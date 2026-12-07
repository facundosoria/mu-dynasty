// What the list of the palette shows: pure functions over the hits and the remembered results.
import { SEARCH_TYPES, type SearchDocument, type SearchType } from './search-documents';
import type { SearchHit } from './search-index.service';

export const MAX_PER_GROUP = 5;
export const MAX_RESULTS = 20;
export const MAX_RECENT = 5;

export type GroupKey = 'quick' | 'recent' | 'items' | 'sets' | 'news' | 'pages';

export interface SearchOption {
  readonly hit: SearchHit;
  /** Its place in the whole list, across the groups. */
  readonly position: number;
}

export interface SearchGroup {
  readonly key: GroupKey;
  readonly title: string;
  readonly options: readonly SearchOption[];
}

interface Draft {
  readonly key: GroupKey;
  readonly title: string;
  readonly hits: readonly SearchHit[];
}

const RESULT_GROUPS: readonly (readonly [GroupKey, string, readonly SearchType[]])[] = [
  ['items', $localize`Items`, ['item']],
  ['sets', $localize`Sets`, ['set', 'ancient']],
  ['news', $localize`Noticias`, ['news']],
  ['pages', $localize`Páginas`, ['page']],
];

function shortcut(url: string, title: string): SearchHit {
  return { id: `quick:${url}`, type: 'page', title, subtitle: $localize`Página`, url, terms: [] };
}

/** What is offered before anything is typed, and when nothing is found. */
export const QUICK_ACCESSES: readonly SearchHit[] = [
  shortcut('/descargas', $localize`Descargas`),
  shortcut('/registro', $localize`Crear cuenta`),
  shortcut('/wiki', $localize`Wiki`),
  shortcut('/ranking', $localize`Ranking`),
];

function numbered(drafts: readonly Draft[]): SearchGroup[] {
  let position = 0;
  return drafts
    .filter((draft) => draft.hits.length > 0)
    .map(({ key, title, hits }) => ({
      key,
      title,
      options: hits.map((hit) => ({ hit, position: position++ })),
    }));
}

/** The hits by kind, keeping their order, within the limits of each group and of the list. */
function byKind(hits: readonly SearchHit[]): Draft[] {
  let left = MAX_RESULTS;
  return RESULT_GROUPS.map(([key, title, types]) => {
    const found = hits
      .filter((hit) => types.includes(hit.type))
      .slice(0, Math.min(MAX_PER_GROUP, left));
    left -= found.length;
    return { key, title, hits: found };
  });
}

export interface ListInput {
  /** The query the hits answer. */
  readonly query: string;
  /** Whether the index has answered for it. */
  readonly answered: boolean;
  readonly hits: readonly SearchHit[];
  readonly recent: readonly SearchHit[];
}

export function listGroups({ query, answered, hits, recent }: ListInput): SearchGroup[] {
  const quick: Draft = { key: 'quick', title: $localize`Accesos rápidos`, hits: QUICK_ACCESSES };
  if (!query.trim()) {
    return numbered([quick, { key: 'recent', title: $localize`Recientes`, hits: recent }]);
  }
  if (!answered) return [];
  return numbered(hits.length > 0 ? byKind(hits) : [quick]);
}

type Stored = Readonly<Record<string, unknown>>;

function isRecord(value: unknown): value is Stored {
  return typeof value === 'object' && value !== null;
}

function isDocument(value: unknown): value is Stored & SearchDocument {
  if (!isRecord(value)) return false;
  const url = value['url'];
  return (
    ['id', 'title', 'subtitle'].every((key) => typeof value[key] === 'string') &&
    SEARCH_TYPES.some((type) => type === value['type']) &&
    typeof url === 'string' &&
    url.startsWith('/')
  );
}

/** The icon of a stored item, only when it is whole: without its cells it cannot be drawn. */
function iconOf({ icon, cells }: Stored): Pick<SearchDocument, 'icon' | 'cells'> {
  if (typeof icon !== 'string' || !isRecord(cells)) return {};
  const { width, height } = cells;
  if (typeof width !== 'number' || typeof height !== 'number') return {};
  return { icon, cells: { width, height } };
}

/** What was stored, without whatever does not look like a result: storage is not trusted. */
export function readRecent(stored: unknown): SearchHit[] {
  if (!Array.isArray(stored)) return [];
  return stored
    .filter(isDocument)
    .slice(0, MAX_RECENT)
    .map((document) => {
      const { id, type, title, subtitle, url } = document;
      return { id, type, title, subtitle, url, ...iconOf(document), terms: [] };
    });
}

/** The results chosen last, newest first and without repeats. */
export function remember(recent: readonly SearchHit[], chosen: SearchHit): SearchHit[] {
  const others = recent.filter((hit) => hit.id !== chosen.id);
  return [{ ...chosen, terms: [] }, ...others].slice(0, MAX_RECENT);
}
