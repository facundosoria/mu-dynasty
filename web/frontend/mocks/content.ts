import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { Marked, type RendererObject, type TokenizerAndRendererExtension } from 'marked';
import sanitizeHtml from 'sanitize-html';
import { parse } from 'yaml';
import type { ZodType } from 'zod';
import type {
  ContentPage,
  ContentPageSlug,
  Faq,
  NewsArticle,
  TocEntry,
} from '../src/app/data-access/models';
import {
  GetContentPage200Response,
  ListFaq200Response,
} from '../src/app/data-access/generated/schemas/content/content.zod';
import { GetNewsArticle200Response } from '../src/app/data-access/generated/schemas/news/news.zod';
import { slugify } from './slug';

export const CONTENT_ROOT = fileURLToPath(new URL('../../content', import.meta.url));
const WIKI_DATA = new URL('../../../docs/wiki/data/wiki-data.json', import.meta.url);

const WORDS_PER_MINUTE = 200;
const MAX_RELATED = 3;
/** Covers are produced at this size (content/README.md). */
const COVER_SIZE = { width: 1280, height: 720 };

/** Internal paths (not protocol relative) and https, as 04-contrato.md §6 allows. */
const SAFE_URL = /^(\/(?![/\\])|https:\/\/)/;

const ALLOWED_TAGS = [
  'p',
  'br',
  'h2',
  'h3',
  'h4',
  'ul',
  'ol',
  'li',
  'strong',
  'em',
  'a',
  'blockquote',
  'code',
  'pre',
  'table',
  'thead',
  'tbody',
  'tr',
  'th',
  'td',
  'img',
  'figure',
  'figcaption',
  'hr',
  'aside',
];

function sanitize(html: string): string {
  return sanitizeHtml(html, {
    allowedTags: ALLOWED_TAGS,
    allowedAttributes: {
      a: ['href', 'title', 'rel', 'target'],
      img: ['src', 'alt', 'width', 'height', 'loading'],
      h2: ['id'],
      h3: ['id'],
      h4: ['id'],
      th: ['scope'],
      aside: ['class'],
    },
    allowedClasses: { aside: ['note', 'warning', 'tip'] },
    allowedSchemes: ['https'],
    allowProtocolRelative: false,
    transformTags: {
      a: (tagName, { href, title }) => {
        const attribs: Record<string, string> = title ? { title } : {};
        if (href && SAFE_URL.test(href)) {
          attribs['href'] = href;
          if (href.startsWith('https://')) {
            Object.assign(attribs, { rel: 'noopener noreferrer', target: '_blank' });
          }
        }
        return { tagName, attribs };
      },
    },
    exclusiveFilter: (frame) => frame.tag === 'img' && !SAFE_URL.test(frame.attribs['src'] ?? ''),
  });
}

interface WikiItem {
  readonly id: string;
  readonly name: string;
}

let itemNames: ReadonlyMap<string, string> | undefined;

function itemName(id: string): string {
  if (!itemNames) {
    const text = readFileSync(WIKI_DATA, 'utf8').replace(/^\uFEFF/, '');
    const { items } = JSON.parse(text) as { items: readonly WikiItem[] };
    itemNames = new Map(items.map((item) => [item.id, item.name]));
  }
  const name = itemNames.get(id);
  if (!name) throw new Error(`The wiki has no item ${id}`);
  return name;
}

function escapeHtml(text: string): string {
  return text.replace(/[&<>"]/g, (char) => `&#${String(char.charCodeAt(0))};`);
}

/** `[[item:8-1]]` and `[[item:8-1|Label]]` become links to the item in the wiki. */
const itemLink: TokenizerAndRendererExtension = {
  name: 'itemLink',
  level: 'inline',
  start: (source) => source.indexOf('[[item:'),
  tokenizer(source) {
    const match = /^\[\[item:(\d+-\d+)(?:\|([^\]]+))?\]\]/.exec(source);
    if (!match) return undefined;
    const [raw, id = '', label] = match;
    return { type: 'itemLink', raw, id, label };
  },
  renderer(token) {
    const id = String(token['id']);
    const name = itemName(id);
    const label = typeof token['label'] === 'string' ? token['label'] : name;
    return `<a href="/wiki/items/${slugify(name)}-${id}">${escapeHtml(label)}</a>`;
  },
};

/** Converts Markdown to the sanitized HTML of the contract and lists its headings. */
export function renderMarkdown(markdown: string): { html: string; toc: TocEntry[] } {
  const toc: TocEntry[] = [];
  const used = new Map<string, number>();

  const renderer: RendererObject = {
    heading({ tokens, depth }) {
      const inner = this.parser.parseInline(tokens);
      const text = sanitizeHtml(inner, { allowedTags: [], allowedAttributes: {} });
      const base = slugify(text) || 'seccion';
      const count = (used.get(base) ?? 0) + 1;
      used.set(base, count);
      const id = count === 1 ? base : `${base}-${String(count)}`;
      if (depth === 2 || depth === 3) toc.push({ id, text: decodeEntities(text), level: depth });
      return `<h${String(depth)} id="${id}">${inner}</h${String(depth)}>\n`;
    },
    // `> [!NOTE]`, `> [!WARNING]` and `> [!TIP]` are notices, not quotes.
    blockquote({ tokens }) {
      const body = this.parser.parse(tokens);
      const notice = /^<p>\[!(NOTE|WARNING|TIP)\]\s*(?:<br\s*\/?>)?\s*/.exec(body);
      if (!notice) return `<blockquote>\n${body}</blockquote>\n`;
      const [marker, kind = ''] = notice;
      const content = `<p>${body.slice(marker.length)}`.replace(/^<p><\/p>\n?/, '');
      return `<aside class="${kind.toLowerCase()}">\n${content}</aside>\n`;
    },
  };

  const marked = new Marked({ gfm: true, async: false, extensions: [itemLink], renderer });
  const html = sanitize(marked.parse(markdown, { async: false }));
  return { html: html.trim(), toc };
}

const ENTITIES: Record<string, string> = { amp: '&', lt: '<', gt: '>', quot: '"', '#39': "'" };

/** The table of contents carries plain text, not HTML. */
function decodeEntities(text: string): string {
  return text.replace(/&(amp|lt|gt|quot|#39);/g, (match, name: string) => ENTITIES[name] ?? match);
}

interface Document {
  readonly meta: Record<string, unknown>;
  readonly body: string;
}

function readDocument(file: string): Document {
  const text = readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
  const match = /^---\n([\s\S]*?)\n---\n?([\s\S]*)$/.exec(text);
  if (!match) throw new Error(`${file} has no YAML front matter`);
  const [, header = '', body = ''] = match;
  return { meta: parse(header) as Record<string, unknown>, body };
}

function isMissing(error: unknown): boolean {
  return error instanceof Error && 'code' in error && error.code === 'ENOENT';
}

/** Returns `fallback` when the file or folder does not exist; any other failure is thrown. */
function ifExists<T>(read: () => T, fallback: T): T {
  try {
    return read();
  } catch (error) {
    if (isMissing(error)) return fallback;
    throw error;
  }
}

/** Validates a loaded value against the contract and names the file that breaks it. */
function validated<T>(schema: ZodType<T>, value: unknown, file: string): T {
  const result = schema.safeParse(value);
  if (result.success) return result.data;
  throw new Error(`${file} does not match the contract`, { cause: result.error });
}

function isoDate(value: unknown): unknown {
  const time = typeof value === 'string' ? Date.parse(value) : Number.NaN;
  return Number.isNaN(time) ? value : new Date(time).toISOString().replace('.000Z', 'Z');
}

function readArticle(file: string): NewsArticle {
  const { meta, body } = readDocument(file);
  const { title, slug, date, category, cover, coverAlt, excerpt, featured, ctaLabel, ctaHref } =
    meta;
  const { html } = renderMarkdown(body);
  const words = body.split(/\s+/).filter(Boolean).length;
  const article = {
    slug,
    title,
    category,
    publishedAt: isoDate(date),
    excerpt,
    cover: cover ? { src: cover, alt: coverAlt, ...COVER_SIZE } : null,
    featured: featured ?? false,
    readingMinutes: Math.max(1, Math.ceil(words / WORDS_PER_MINUTE)),
    bodyHtml: html,
    callToAction: ctaLabel && ctaHref ? { label: ctaLabel, href: ctaHref } : null,
    related: [],
  };
  return validated(GetNewsArticle200Response, article, file);
}

/** The fields a listing of news carries. */
export function summaryOf(article: NewsArticle): NewsArticle['related'][number] {
  const { slug, title, category, publishedAt, excerpt, cover, featured } = article;
  return { slug, title, category, publishedAt, excerpt, cover, featured };
}

/** Every news article, newest first, each with others of its category as related. */
export function loadNews(root: string = CONTENT_ROOT): NewsArticle[] {
  const folder = join(root, 'noticias');
  const articles = ifExists(() => readdirSync(folder), [])
    .filter((name) => name.endsWith('.md'))
    .map((name) => readArticle(join(folder, name)))
    .sort((a, b) => b.publishedAt.localeCompare(a.publishedAt));

  return articles.map((article) => ({
    ...article,
    related: articles
      .filter((other) => other.slug !== article.slug && other.category === article.category)
      .slice(0, MAX_RELATED)
      .map(summaryOf),
  }));
}

/** A text page, or null while it has not been written. */
export function loadPage(slug: ContentPageSlug, root: string = CONTENT_ROOT): ContentPage | null {
  const file = join(root, 'paginas', `${slug}.md`);
  return ifExists(() => {
    const { meta, body } = readDocument(file);
    const { html, toc } = renderMarkdown(body);
    const page = {
      slug,
      title: meta['title'],
      updatedAt: isoDate(meta['updatedAt']),
      toc,
      bodyHtml: html,
    };
    return validated(GetContentPage200Response, page, file);
  }, null);
}

interface FaqSource {
  readonly answer: string;
}

/** The frequently asked questions, in editorial order. */
export function loadFaq(root: string = CONTENT_ROOT): Faq {
  const file = join(root, 'faq.yaml');
  const entries = ifExists(
    () => parse(readFileSync(file, 'utf8')) as readonly (FaqSource & Record<string, unknown>)[],
    [],
  );
  const faq = {
    items: entries.map(({ id, topic, question, answer, featured }) => ({
      id,
      topic,
      question,
      answerHtml: renderMarkdown(answer).html,
      featured: featured ?? false,
    })),
  };
  return validated(ListFaq200Response, faq, file);
}
