import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { RESPONSE_INIT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { Router, TitleStrategy, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MuTitleStrategy } from '@core';
import { WIKI_DATA_LOADER } from '@data-access/wiki';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { APP_ROUTES } from './app.routes';
import { KIT_SECTIONS } from './features/kit';

const response: ResponseInit = {};

async function open(url: string): Promise<Element> {
  // jsdom has none, and the catalog defers its later groups until they are seen.
  vi.stubGlobal(
    'IntersectionObserver',
    vi.fn(function () {
      return { observe: vi.fn(), unobserve: vi.fn(), disconnect: vi.fn() };
    }),
  );
  TestBed.configureTestingModule({
    providers: [
      provideRouter(APP_ROUTES, withComponentInputBinding()),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: TitleStrategy, useExisting: MuTitleStrategy },
      { provide: RESPONSE_INIT, useValue: response },
      {
        provide: WIKI_DATA_LOADER,
        useValue: {
          load: () =>
            Promise.resolve(
              JSON.parse(readFileSync(resolve('public/wiki/wiki-data.json'), 'utf8')) as unknown,
            ),
        },
      },
    ],
  });
  // Only the title of `/_kit` matters here, and drawing every sample of its sections is slow.
  for (const { component } of KIT_SECTIONS) {
    TestBed.overrideComponent(component, { set: { template: '' } });
  }
  const harness = await RouterTestingHarness.create(url);
  // The screens of the wiki are deferred and wait for their data. The frame of the site asks
  // the API, which never answers here, so the application is never stable: the heading is
  // what is waited for.
  if (url.startsWith('/wiki')) {
    await vi.waitFor(
      () => {
        harness.detectChanges();
        expect(harness.routeNativeElement?.querySelector('h1')).toBeTruthy();
      },
      { timeout: 4000 },
    );
    harness.detectChanges();
  }
  const shell = harness.routeNativeElement;
  if (!shell) throw new Error(`Nothing was routed for ${url}`);
  return shell;
}

const SUFFIX = ' · MU Dynasty';

describe('application routes', () => {
  it.each([
    ['/informacion', 'Información del servidor', 'Información del servidor'],
    ['/noticias', 'Noticias', 'Noticias'],
    ['/noticias/gran-apertura', 'Noticia', 'Noticia'],
    ['/ranking', 'Ranking', 'Ranking'],
    ['/descargas', 'Descargas', 'Descargas'],
    ['/registro', 'Pre-registro', 'Pre-registro'],
    ['/acceder', 'Acceder', 'Acceder'],
    ['/legal', 'Términos', 'Términos'],
    ['/legal/privacidad', 'Privacidad', 'Privacidad'],
    ['/legal/reglas', 'Reglas', 'Reglas'],
    ['/wiki', 'Wiki de items', 'Wiki de items'],
    ['/wiki/items/dragon-armor-8-1', 'Dragon Armor', 'Dragon Armor'],
    ['/wiki/sets', 'Comparador de sets', 'Comparador de sets'],
    ['/wiki/sets/dragon-1', 'Set Dragon', 'Set Dragon'],
    ['/wiki/ancient', 'Ancient sets', 'Ancient sets'],
    ['/wiki/refinamiento', 'Curva de refinamiento', 'Curva de refinamiento'],
    ['/_kit', 'Kit de diseño', 'Kit de diseño'],
    ['/no-existe', 'Página no encontrada', 'Esta página se perdió en la niebla'],
  ])('shows %s with its title', async (url, title, heading) => {
    const shell = await open(url);

    expect(TestBed.inject(Title).getTitle()).toBe(title + SUFFIX);
    expect(shell.querySelector('h1')?.textContent.trim()).toBe(heading);
  });

  it('shows the home page without a suffix in the title', async () => {
    const shell = await open('/');

    expect(TestBed.inject(Title).getTitle()).toBe('MU Dynasty · Reforge');
    expect(TestBed.inject(Meta).getTag('property="og:image"')?.content).toContain(
      '/img/hero/storm-1280.webp',
    );
    expect(shell.querySelector('h1 [role="img"]')?.getAttribute('aria-label')).toBe(
      'MU Dynasty · Reforge',
    );
  });

  it('answers 404 for an address that does not exist', async () => {
    response.status = 200;

    await open('/no-existe');

    expect(response.status).toBe(404);
    expect(TestBed.inject(Router).url).toBe('/no-existe');
  });
});
