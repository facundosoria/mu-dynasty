// Builds the index of the search of the site from the wiki data, the news and the questions of
// the repository. The browser only downloads it when the search is first opened.
// The labels shared with the application are written with `$localize`.
import '@angular/localize/init';
import MiniSearch from 'minisearch';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { gzipSync } from 'node:zlib';
import { CONTENT_ROOT, loadFaq, loadNews } from '../mocks/content';
import type { Faq, NewsArticle } from '../src/app/data-access/models';
import type { ClassKey, WikiData } from '../src/app/data-access/wiki/wiki-data';
import { parseWikiData } from '../src/app/data-access/wiki/wiki-data.guard';
import { INFORMATION_SECTIONS } from '../src/app/features/information/information-sections';
import {
  INDEX_OPTIONS,
  MANIFEST_FILE,
  type IndexedDocument,
  type SearchManifest,
} from '../src/app/features/search/search-documents';
import { iconPath } from '../src/app/features/wiki/domain/icons';
import { BASE_CONFIG } from '../src/app/features/wiki/domain/simulation';
import { ancientSlug, itemSlug, setSlug } from '../src/app/features/wiki/domain/slugs';
import { NEWS_CATEGORY_LABELS } from '../src/app/widgets/news/news-categories';
import { CLASS_FAMILY_LABELS } from '../src/app/widgets/ranking/class-family-labels';

export const COMPRESSED_LIMIT_BYTES = 150 * 1024;

const FRONTEND = resolve(import.meta.dirname, '..');
const WIKI_DATA = resolve(FRONTEND, '../../docs/wiki/data/wiki-data.json');
const TARGET = join(FRONTEND, 'public/search');
const INDEX_FILE = /^search-index\.[0-9a-f]+\.json$/;

export interface SearchSources {
  readonly wiki: WikiData;
  readonly news: readonly NewsArticle[];
  readonly faq: Faq;
}

function classWords(classes: readonly ClassKey[]): string[] {
  return classes.flatMap((key) => [key, CLASS_FAMILY_LABELS[key]]);
}

function itemDocuments({ items }: WikiData): IndexedDocument[] {
  return items.map((item) => ({
    id: `item:${item.id}`,
    type: 'item',
    title: item.name,
    // The family tells apart the items that share a name, as the Lucky pieces do.
    subtitle: [item.groupName, item.family].filter(Boolean).join(' · '),
    url: `/wiki/items/${itemSlug(item)}`,
    icon: iconPath(item, BASE_CONFIG),
    cells: { width: item.width, height: item.height },
    keywords: [item.weaponType, item.groupName, ...classWords(item.classes)].join(' '),
  }));
}

function setDocuments({ sets, ancientSets }: WikiData): IndexedDocument[] {
  return [
    ...sets.map((set): IndexedDocument => ({
      id: `set:${String(set.number)}`,
      type: 'set',
      title: set.name,
      // Several sets share a name: the classes and the place tell them apart.
      subtitle: [
        `Set de ${String(set.pieceCount)} piezas`,
        set.classes.map((key) => key.toUpperCase()).join(' '),
        set.tierLabel,
      ].join(' · '),
      url: `/wiki/sets/${setSlug(set)}`,
      keywords: 'set',
    })),
    ...ancientSets.map((set): IndexedDocument => ({
      id: `ancient:${ancientSlug(set)}`,
      type: 'ancient',
      title: set.name,
      subtitle: 'Set ancient',
      url: `/wiki/ancient#${ancientSlug(set)}`,
      keywords: 'set ancient',
    })),
  ];
}

function newsDocuments(news: readonly NewsArticle[]): IndexedDocument[] {
  return news.map((note) => ({
    id: `news:${note.slug}`,
    type: 'news',
    title: note.title,
    subtitle: `Noticia · ${NEWS_CATEGORY_LABELS[note.category]}`,
    url: `/noticias/${note.slug}`,
    keywords: `${note.excerpt} ${NEWS_CATEGORY_LABELS[note.category]}`,
  }));
}

type Page = readonly [url: string, title: string, subtitle: string, keywords: string];

const PAGES: readonly Page[] = [
  ['/', 'Inicio', 'Página', 'portada mu dynasty reforge apertura'],
  ['/informacion', 'Información del servidor', 'Página', 'rates versión clases sistema eventos'],
  ['/noticias', 'Noticias', 'Página', 'novedades eventos mantenimiento parches'],
  ['/ranking', 'Ranking', 'Página', 'personajes guilds clasificación nivel'],
  ['/wiki', 'Wiki', 'Página', 'items armas armaduras alas catálogo'],
  ['/wiki/sets', 'Sets', 'Wiki', 'armaduras comparador bonus'],
  ['/wiki/ancient', 'Ancient', 'Wiki', 'sets ancient bonus'],
  ['/wiki/refinamiento', 'Refinamiento', 'Wiki', 'joyas mejorar nivel tiers curva'],
  ['/descargas', 'Descargas', 'Página', 'descargar cliente juego instalar requisitos windows'],
  ['/registro', 'Crear cuenta', 'Página', 'registro registrarse pre-registro usuario'],
  ['/acceder', 'Acceder', 'Página', 'iniciar sesión ingresar cuenta contraseña'],
  ['/legal/terminos', 'Términos', 'Legales', 'condiciones del servicio'],
  ['/legal/privacidad', 'Privacidad', 'Legales', 'datos personales'],
  ['/legal/reglas', 'Reglas de convivencia', 'Legales', 'normas sanciones'],
];

type SectionId = (typeof INFORMATION_SECTIONS)[number]['id'];

/** The parts of the information page that the search offers, with the words that find them. */
const ANCHORS: Partial<Record<SectionId, string>> = {
  rates: 'experiencia drop zen puntos por nivel máximo',
  eventos: 'blood castle devil square chaos castle horarios',
  comandos: 'chat órdenes barra',
  reglas: 'normas convivencia sanciones',
  faq: 'dudas ayuda soporte',
};

function pageDocuments(faq: Faq): IndexedDocument[] {
  const page = (id: string, [url, title, subtitle, keywords]: Page): IndexedDocument => ({
    id,
    type: 'page',
    title,
    subtitle,
    url,
    keywords,
  });
  return [
    ...PAGES.map((entry) => page(`page:${entry[0]}`, entry)),
    ...INFORMATION_SECTIONS.flatMap(({ id, title }) => {
      const keywords = ANCHORS[id];
      const url = `/informacion#${id}`;
      return keywords ? [page(`page:${url}`, [url, title, 'Información', keywords])] : [];
    }),
    ...faq.items.map(({ id, question }) =>
      page(`faq:${id}`, ['/informacion#faq', question, 'Preguntas frecuentes', '']),
    ),
  ];
}

export function buildDocuments({ wiki, news, faq }: SearchSources): IndexedDocument[] {
  return [
    ...itemDocuments(wiki),
    ...setDocuments(wiki),
    ...newsDocuments(news),
    ...pageDocuments(faq),
  ];
}

/** The serialized index, ready for `MiniSearch.loadJSON`. */
export function serializeIndex(documents: readonly IndexedDocument[]): string {
  const index = new MiniSearch<IndexedDocument>(INDEX_OPTIONS);
  index.addAll(documents);
  return JSON.stringify(index);
}

export interface WrittenIndex {
  readonly manifest: SearchManifest;
  readonly bytes: number;
  readonly gzipBytes: number;
}

/** Writes the index under a name that changes with its content, and the manifest naming it. */
export function writeIndex(
  documents: readonly IndexedDocument[],
  target: string,
  limit: number = COMPRESSED_LIMIT_BYTES,
): WrittenIndex {
  const json = serializeIndex(documents);
  const gzipBytes = gzipSync(json).byteLength;
  if (gzipBytes > limit) {
    throw new Error(
      `The search index weighs ${String(gzipBytes)} bytes compressed; the limit is ${String(limit)}`,
    );
  }
  const hash = createHash('sha256').update(json).digest('hex').slice(0, 10);
  const manifest = { index: `search-index.${hash}.json`, documents: documents.length };
  mkdirSync(target, { recursive: true });
  writeFileSync(join(target, manifest.index), json);
  writeFileSync(join(target, MANIFEST_FILE), `${JSON.stringify(manifest)}\n`);
  // Written first and cleaned afterwards: another run may be reading the folder.
  for (const name of readdirSync(target)) {
    if (INDEX_FILE.test(name) && name !== manifest.index)
      rmSync(join(target, name), { force: true });
  }
  return { manifest, bytes: Buffer.byteLength(json), gzipBytes };
}

/** The sources of the repository. A folder that is missing would leave the search half empty. */
export function readSources(contentRoot: string = CONTENT_ROOT): SearchSources {
  for (const path of [WIKI_DATA, contentRoot]) {
    if (!existsSync(path)) {
      throw new Error(`search:index: ${path} does not exist. In a sparse checkout, add it.`);
    }
  }
  const wiki = parseWikiData(JSON.parse(readFileSync(WIKI_DATA, 'utf8').replace(/^\uFEFF/, '')));
  return { wiki, news: loadNews(contentRoot), faq: loadFaq(contentRoot) };
}

if (import.meta.url === pathToFileURL(process.argv[1] ?? '').href) {
  const documents = buildDocuments(readSources());
  const { manifest, bytes, gzipBytes } = writeIndex(documents, TARGET);
  console.log(
    `search:index: ${String(manifest.documents)} documents in ${manifest.index}, ` +
      `${(bytes / 1024).toFixed(1)} KB (${(gzipBytes / 1024).toFixed(1)} KB gzip).`,
  );
}
