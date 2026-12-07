import MiniSearch from 'minisearch';
import { mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { gzipSync } from 'node:zlib';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import {
  INDEX_OPTIONS,
  type IndexedDocument,
  type SearchDocument,
  type SearchType,
} from '../src/app/features/search/search-documents';
import { ancientSlug, itemSlug, setSlug } from '../src/app/features/wiki/domain/slugs';
import {
  COMPRESSED_LIMIT_BYTES,
  buildDocuments,
  readSources,
  serializeIndex,
  writeIndex,
} from './build-search-index';

const sources = readSources();
const documents = buildDocuments(sources);
const index = MiniSearch.loadJSON<IndexedDocument>(serializeIndex(documents), INDEX_OPTIONS);

const ofType = (type: SearchType): IndexedDocument[] =>
  documents.filter((document) => document.type === type);

const found = (query: string): SearchDocument[] =>
  index.search(query) as unknown as SearchDocument[];

const urls = (query: string): string[] => found(query).map((document) => document.url);

describe('the documents of the search', () => {
  it('are one per item, set, ancient set and note, plus the pages and the questions', () => {
    expect(ofType('item')).toHaveLength(602);
    expect(ofType('set')).toHaveLength(68);
    expect(ofType('ancient')).toHaveLength(38);
    expect(ofType('news')).toHaveLength(sources.news.length);
    expect(sources.news.length).toBeGreaterThan(0);
    // 15 pages, 5 parts of the information page and one entry per question.
    expect(ofType('page')).toHaveLength(15 + 5 + sources.faq.items.length);
    expect(new Set(documents.map((document) => document.id)).size).toBe(documents.length);
  });

  it('never show two results of the wiki that look the same', () => {
    const looks = documents
      .filter((document) => document.type !== 'page')
      .map(({ type, title, subtitle }) => `${type}|${title}|${subtitle}`);

    expect(new Set(looks).size).toBe(looks.length);
  });

  it('lead to the addresses the domain of the wiki builds', () => {
    const { items, sets, ancientSets } = sources.wiki;

    expect(ofType('item').map((document) => document.url)).toEqual(
      items.map((item) => `/wiki/items/${itemSlug(item)}`),
    );
    expect(ofType('set').map((document) => document.url)).toEqual(
      sets.map((set) => `/wiki/sets/${setSlug(set)}`),
    );
    expect(ofType('ancient').map((document) => document.url)).toEqual(
      ancientSets.map((set) => `/wiki/ancient#${ancientSlug(set)}`),
    );
  });

  it('point at routes of the application', () => {
    const routes = readFileSync(join(import.meta.dirname, '../src/app/app.routes.ts'), 'utf8');
    const first = ofType('page').map(({ url }) => url.split(/[/#]/)[1] ?? '');

    for (const segment of new Set(first)) expect(routes).toContain(`path: '${segment}'`);
  });

  it('keep only what a result shows, and an icon for the items alone', () => {
    const dragon = documents.find((document) => document.id === 'item:8-1');
    const [stored] = found('dragon armor');

    expect(dragon?.icon).toBe('/img/items/item_8_1_0.png');
    expect(dragon?.cells).toEqual({ width: 2, height: 3 });
    expect(documents.filter((document) => document.icon)).toHaveLength(602);
    expect(Object.keys(stored ?? {})).toEqual(
      expect.arrayContaining(['id', 'type', 'title', 'subtitle', 'url', 'icon']),
    );
    expect(stored).not.toHaveProperty('keywords');
  });
});

describe('the search over the real index', () => {
  it('finds an item by its name, also with typos', () => {
    for (const query of ['dragon armor', 'dragn armr']) {
      expect(found(query)[0]?.title).toBe('Dragon Armor');
      expect(urls(query)).toContain('/wiki/items/dragon-armor-8-1');
    }
  });

  it('does not care about accents or case', () => {
    expect(urls('información')).toEqual(urls('INFORMACION'));
    expect(urls('informacion')[0]).toBe('/informacion');
  });

  it('finds a note by its title, a page, a part of the information page and an ancient set', () => {
    const [note] = sources.news;

    expect(urls(note?.title ?? '')[0]).toBe(`/noticias/${note?.slug ?? ''}`);
    expect(urls('descargas')).toContain('/descargas');
    expect(urls('eventos')).toContain('/informacion#eventos');
    expect(urls('warrior ancient')).toContain('/wiki/ancient#warrior');
  });

  it('finds the items of a class', () => {
    expect(found('rage fighter').length).toBeGreaterThan(0);
  });
});

describe('writeIndex', () => {
  let folder: string;

  beforeEach(() => {
    folder = mkdtempSync(join(tmpdir(), 'mu-search-'));
  });
  afterEach(() => {
    rmSync(folder, { recursive: true, force: true });
  });

  it('writes the index under a hashed name, and the manifest that names it', () => {
    writeFileSync(join(folder, 'search-index.0123abcdef.json'), '{}');

    const { manifest, gzipBytes } = writeIndex(documents, folder);

    expect(manifest.index).toMatch(/^search-index\.[0-9a-f]{10}\.json$/);
    expect(manifest.documents).toBe(documents.length);
    expect(readdirSync(folder).sort()).toEqual(['manifest.json', manifest.index]);
    expect(JSON.parse(readFileSync(join(folder, 'manifest.json'), 'utf8'))).toEqual(manifest);
    expect(gzipBytes).toBe(gzipSync(readFileSync(join(folder, manifest.index))).byteLength);
    expect(gzipBytes).toBeLessThan(COMPRESSED_LIMIT_BYTES);
  });

  it('names the same content the same way', () => {
    expect(writeIndex(documents, folder).manifest).toEqual(writeIndex(documents, folder).manifest);
  });

  it('refuses an index over the limit, and writes nothing', () => {
    expect(() => writeIndex(documents, folder, 1024)).toThrow(/the limit is 1024/);
    expect(readdirSync(folder)).toEqual([]);
  });
});

describe('readSources', () => {
  it('refuses to build a search without the content', () => {
    expect(() => readSources(join(tmpdir(), 'mu-no-content'))).toThrow(/does not exist/);
  });
});
