import { describe, expect, it } from 'vitest';
import { ContentPageSlug } from '../src/app/data-access/generated/models/content-page-slug';
import { loadFaq, loadPage } from './content';

const ALLOWED =
  /^(p|br|h[2-4]|ul|ol|li|strong|em|a|blockquote|code|pre|table|thead|tbody|tr|th|td|img|figure|figcaption|hr|aside)$/;

const tagsOf = (html: string): string[] =>
  Array.from(html.matchAll(/<\/?([a-z0-9]+)/gi), (match) => match[1] ?? '');

describe('content of the repository', () => {
  it.each(Object.values(ContentPageSlug))('loads the page %s with allowed HTML only', (slug) => {
    const page = loadPage(slug);

    expect(page?.updatedAt).toBe('2026-11-30T00:00:00Z');
    expect(tagsOf(page?.bodyHtml ?? '').filter((tag) => !ALLOWED.test(tag))).toEqual([]);
  });

  it.each([
    ['terminos', 'warning'],
    ['privacidad', 'warning'],
    ['reglas', 'note'],
  ] as const)('marks %s as a draft', (slug, kind) => {
    expect(loadPage(slug)?.bodyHtml.startsWith(`<aside class="${kind}">`)).toBe(true);
    expect(loadPage(slug)?.bodyHtml).toContain('Borrador a revisar');
  });

  it('numbers the eight rules of the draft', () => {
    const list = /<ol>([\s\S]*?)<\/ol>/.exec(loadPage('reglas')?.bodyHtml ?? '')?.[1] ?? '';

    expect(list.match(/<li>/g)).toHaveLength(8);
  });

  it('loads at least twelve questions, five of them for the home page', () => {
    const { items } = loadFaq();
    const topics = (topic: string) => items.filter((item) => item.topic === topic).length;

    expect(items.length).toBeGreaterThanOrEqual(12);
    expect(new Set(items.map((item) => item.id)).size).toBe(items.length);
    expect(items.filter((item) => item.featured).map((item) => item.topic)).toEqual(
      Array(5).fill('general'),
    );
    expect([topics('descargas'), topics('cuentas'), topics('soporte')]).toEqual([4, 2, 1]);
    const tags = items.flatMap((item) => tagsOf(item.answerHtml));
    expect(tags.filter((tag) => !ALLOWED.test(tag))).toEqual([]);
  });
});
