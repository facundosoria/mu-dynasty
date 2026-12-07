import { Component, DOCUMENT, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { bootstrapApplication } from '@angular/platform-browser';
import { HeadService } from './head.service';

const CANONICAL = 'https://mudynasty.example/noticias/a';
const ARTICLE = { '@type': 'NewsArticle', headline: 'A </script>' };
const JSON_LD = 'script[type="application/ld+json"]';

@Component({ selector: 'mu-head-probe', template: '' })
class HeadProbe {
  constructor() {
    const head = inject(HeadService);
    head.setLink('canonical', CANONICAL);
    head.setJsonLd(ARTICLE);
  }
}

/** The DOM classes of the global object, the ones the server platform replaces. */
function globalClasses(): Map<string, unknown> {
  const names = Object.getOwnPropertyNames(globalThis).filter((name) => /^[A-Z]/.test(name));
  return new Map(names.map((name) => [name, Reflect.get(globalThis, name) as unknown]));
}

/**
 * Importing `@angular/platform-server`, and rendering with it, put the DOM classes of the
 * server on the global object and say that this is a server. A worker runs more than one spec
 * file, so all of it goes back to what it was.
 */
async function leavingGlobalsAsTheyWere<T>(run: () => Promise<T>): Promise<T> {
  const names = new Set(Object.getOwnPropertyNames(globalThis));
  const classes = globalClasses();
  try {
    return await run();
  } finally {
    for (const name of Object.getOwnPropertyNames(globalThis)) {
      if (!names.has(name)) Reflect.deleteProperty(globalThis, name);
    }
    for (const [name, original] of classes) {
      // Assigned, not redefined: the test environment forwards these through accessors.
      if (Reflect.get(globalThis, name) !== original) Reflect.set(globalThis, name, original);
    }
  }
}

function renderOnTheServer(): Promise<string> {
  return leavingGlobalsAsTheyWere(async () => {
    // Imported here: a static import would change the globals before they can be kept.
    const { provideServerRendering, renderApplication } = await import('@angular/platform-server');
    return renderApplication(
      (context) =>
        bootstrapApplication(HeadProbe, { providers: [provideServerRendering()] }, context),
      { document: '<html><head></head><body><mu-head-probe></mu-head-probe></body></html>' },
    );
  });
}

describe('HeadService in the server render', () => {
  // The document of the server is not the one of a browser: its head has no `append`.
  it('writes the canonical link and the structured data', async () => {
    const ofTheBrowser = globalThis.HTMLHeadElement;

    const html = await renderOnTheServer();

    expect(globalThis.HTMLHeadElement).toBe(ofTheBrowser);
    const rendered = new DOMParser().parseFromString(html, 'text/html');

    expect(rendered.querySelector('link[rel="canonical"]')?.getAttribute('href')).toBe(CANONICAL);
    const script = rendered.querySelector(JSON_LD)?.textContent ?? '';
    expect(JSON.parse(script)).toEqual(ARTICLE);
  });
});

describe('HeadService in a browser with Trusted Types', () => {
  const view = globalThis as { trustedTypes?: unknown };
  const setup = () => {
    const head = TestBed.inject(HeadService);
    const document = TestBed.inject(DOCUMENT);
    return { head, script: () => document.head.querySelector(JSON_LD) };
  };

  afterEach(() => {
    delete view.trustedTypes;
    setup().head.setJsonLd(null);
  });

  it('keeps the script of the server render, without touching it', () => {
    const { head, script } = setup();
    head.setJsonLd(ARTICLE);
    const served = script();
    view.trustedTypes = {};

    head.setJsonLd(ARTICLE);

    expect(served).not.toBeNull();
    expect(script()).toBe(served);
  });

  it('removes the data of the previous page and writes no script', () => {
    const { head, script } = setup();
    head.setJsonLd(ARTICLE);
    view.trustedTypes = {};

    head.setJsonLd({ '@type': 'NewsArticle', headline: 'B' });

    expect(script()).toBeNull();
  });

  it('still sets links', () => {
    const { head } = setup();
    view.trustedTypes = {};

    head.setLink('canonical', CANONICAL);

    const link = TestBed.inject(DOCUMENT).head.querySelector('link[rel="canonical"]');
    expect(link?.getAttribute('href')).toBe(CANONICAL);
    head.setLink('canonical', null);
  });
});
