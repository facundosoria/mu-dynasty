import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { loadFaq, loadNews, loadPage, renderMarkdown } from './content';

const roots: string[] = [];

/** A throwaway content folder with the given files, written with CRLF as in the repository. */
function contentWith(files: Record<string, string>): string {
  const root = mkdtempSync(join(tmpdir(), 'mu-content-'));
  roots.push(root);
  for (const [name, text] of Object.entries(files)) {
    mkdirSync(dirname(join(root, name)), { recursive: true });
    writeFileSync(join(root, name), text.replaceAll('\n', '\r\n'));
  }
  return root;
}

const note = (header: Record<string, string>, body = 'Texto.'): string =>
  `---\n${Object.entries(header)
    .map(([key, value]) => `${key}: ${value}`)
    .join('\n')}\n---\n${body}\n`;

const header = (slug: string, date: string, extra: Record<string, string> = {}) => ({
  title: `Nota ${slug}`,
  slug,
  date,
  category: 'novedades',
  excerpt: 'Bajada.',
  ...extra,
});

afterAll(() => {
  for (const root of roots) rmSync(root, { recursive: true, force: true });
});

describe('renderMarkdown', () => {
  it('drops scripts and their content', () => {
    const { html } = renderMarkdown('Hola\n\n<script>alert(1)</script>');

    expect(html).toBe('<p>Hola</p>');
  });

  it.each([
    '[clic](javascript:alert(1))',
    '<a href="javascript:alert(1)">clic</a>',
    '<a href=" JaVaScRiPt:alert(1)">clic</a>',
    '[clic](//evil.example)',
    '<a href="/\\evil.example">clic</a>',
    '[clic](http://plain.example)',
    '[clic](data:text/html,x)',
  ])('removes the unsafe address of %s', (markdown) => {
    expect(renderMarkdown(markdown).html).toBe('<p><a>clic</a></p>');
  });

  it('drops event handlers, inline styles and images from unsafe addresses', () => {
    const { html } = renderMarkdown(
      '<p onclick="x()" style="color:red">Hola<img src="javascript:x" onerror="x()"></p>',
    );

    expect(html).toBe('<p>Hola</p>');
  });

  it('opens external links apart and keeps internal ones as they are', () => {
    const { html } = renderMarkdown('[a](https://example.org) [b](/registro)');

    expect(html).toBe(
      '<p><a href="https://example.org" rel="noopener noreferrer" target="_blank">a</a> <a href="/registro">b</a></p>',
    );
  });

  it('links an item by its id, with its wiki name or with a label', () => {
    const { html } = renderMarkdown('[[item:8-1]] y [[item:8-1|la <armadura>]]');

    expect(html).toBe(
      '<p><a href="/wiki/items/dragon-armor-8-1">Dragon Armor</a> y <a href="/wiki/items/dragon-armor-8-1">la &lt;armadura&gt;</a></p>',
    );
  });

  it('fails on an item the wiki does not have', () => {
    expect(() => renderMarkdown('[[item:99-999]]')).toThrow('99-999');
  });

  it.each(['note', 'warning', 'tip'])('turns a %s block into a notice', (kind) => {
    const { html } = renderMarkdown(`> [!${kind.toUpperCase()}]\n> Cuidado.`);

    expect(html).toBe(`<aside class="${kind}">\n<p>Cuidado.</p>\n</aside>`);
  });

  it('keeps an ordinary quote as a quote', () => {
    expect(renderMarkdown('> Cita.').html).toBe('<blockquote>\n<p>Cita.</p>\n</blockquote>');
  });

  it('gives every heading a unique id and lists levels two and three', () => {
    const { html, toc } = renderMarkdown(
      '## Cuentas & más\n\n### Menores\n\n## Cuentas & más\n\n#### Detalle',
    );

    expect(toc).toEqual([
      { id: 'cuentas-amp-mas', text: 'Cuentas & más', level: 2 },
      { id: 'menores', text: 'Menores', level: 3 },
      { id: 'cuentas-amp-mas-2', text: 'Cuentas & más', level: 2 },
    ]);
    expect(html).toContain('<h4 id="detalle">Detalle</h4>');
  });
});

describe('loadNews', () => {
  it('reads the front matter of every note, newest first, with related notes', () => {
    const root = contentWith({
      'noticias/2026-12-01-vieja.md': note(header('vieja', '2026-12-01T15:00:00Z')),
      'noticias/2026-12-09-nueva.md': note(
        header('nueva', '2026-12-09', {
          cover: '/img/news/nueva.avif',
          coverAlt: 'Portada',
          featured: 'true',
          ctaLabel: 'Crear cuenta',
          ctaHref: '/registro',
        }),
        'palabra '.repeat(201),
      ),
    });

    const [newest, oldest] = loadNews(root);

    expect(newest).toMatchObject({
      slug: 'nueva',
      publishedAt: '2026-12-09T00:00:00Z',
      featured: true,
      readingMinutes: 2,
      cover: { src: '/img/news/nueva.avif', alt: 'Portada', width: 1280, height: 720 },
      callToAction: { label: 'Crear cuenta', href: '/registro' },
      related: [{ slug: 'vieja' }],
    });
    expect(oldest).toMatchObject({ cover: null, callToAction: null, featured: false });
  });

  it('names the file that breaks the contract', () => {
    const root = contentWith({
      'noticias/mala.md': note(header('mala', '2026-12-01', { category: 'otra' })),
    });

    expect(() => loadNews(root)).toThrow('mala.md does not match the contract');
  });

  it('rejects a file without front matter', () => {
    const root = contentWith({ 'noticias/sin.md': 'Texto suelto.' });

    expect(() => loadNews(root)).toThrow('no YAML front matter');
  });

  it('is empty without a news folder', () => {
    expect(loadNews(contentWith({}))).toEqual([]);
  });

  it('loads the notes of the repository', () => {
    expect(loadNews().map((article) => article.slug)).toContain('anunciamos-la-gran-apertura');
  });
});

describe('loadPage', () => {
  it('returns the page with its table of contents', () => {
    const root = contentWith({
      'paginas/reglas.md': note(
        { title: 'Reglas', updatedAt: '2026-11-30' },
        '## Cuentas\n\nUna por persona.',
      ),
    });

    expect(loadPage('reglas', root)).toMatchObject({
      slug: 'reglas',
      title: 'Reglas',
      updatedAt: '2026-11-30T00:00:00Z',
      toc: [{ id: 'cuentas', text: 'Cuentas', level: 2 }],
    });
  });

  it('is null while the page is not written', () => {
    expect(loadPage('terminos', contentWith({}))).toBeNull();
  });
});

describe('loadFaq', () => {
  it('renders the answers', () => {
    const root = contentWith({
      'faq.yaml': '- id: es-gratis\n  topic: general\n  question: ¿Es gratis?\n  answer: "**Sí.**"',
    });

    expect(loadFaq(root).items).toEqual([
      {
        id: 'es-gratis',
        topic: 'general',
        question: '¿Es gratis?',
        answerHtml: '<p><strong>Sí.</strong></p>',
        featured: false,
      },
    ]);
  });

  it('is empty without a faq file', () => {
    expect(loadFaq(contentWith({}))).toEqual({ items: [] });
  });
});
