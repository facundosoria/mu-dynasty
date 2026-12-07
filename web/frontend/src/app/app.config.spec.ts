import { provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID, ErrorHandler } from '@angular/core';
import { DeferBlockBehavior, TestBed } from '@angular/core/testing';
import { RenderMode } from '@angular/ssr';
import { ClipboardService, ERROR_NOTIFIER, GlobalErrorHandler } from '@core';
import { WIKI_DATA_LOADER } from '@data-access/wiki';
import { COPY_HANDLER, ToastService } from '@shared/ui';
import { render, screen } from '@testing-library/angular';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { App } from './app';
import { appConfig } from './app.config';
import { config } from './app.config.server';
import { SERVER_ROUTES } from './app.routes.server';

/** The copy that `wiki:sync` puts among the static files before the tests. */
const wikiJson = (): unknown =>
  JSON.parse(readFileSync(resolve('public/wiki/wiki-data.json'), 'utf8'));

describe('application configuration', () => {
  // Importing the server configuration leaves Angular in server mode for the whole test
  // process, where no `afterNextRender` runs: the files that come next would fail.
  afterAll(() => {
    (globalThis as { ngServerMode?: boolean | undefined }).ngServerMode = undefined;
  });

  it('provides everything the application needs, in Spanish', async () => {
    const { navigate } = await render(App, {
      // The development tools of this build wait in a deferred block.
      deferBlockBehavior: DeferBlockBehavior.Playthrough,
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    await navigate('/ranking');

    expect(screen.getByRole('main')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Saltar al contenido' })).toBeTruthy();
    expect(await screen.findByRole('button', { name: 'Escenarios' })).toBeTruthy();
    expect(TestBed.inject(LOCALE_ID)).toBe('es-AR');
    expect(TestBed.inject(ErrorHandler)).toBeInstanceOf(GlobalErrorHandler);
  });

  it('tells the player about an unexpected error with a toast', () => {
    TestBed.configureTestingModule({ providers: [...appConfig.providers] });

    TestBed.inject(ERROR_NOTIFIER)({ title: 'Algo salió mal', action: 'Probá de nuevo.' });

    expect(TestBed.inject(ToastService).current()).toMatchObject({
      message: 'Algo salió mal. Probá de nuevo.',
      tone: 'danger',
    });
  });

  it('copies with the clipboard of the application', async () => {
    TestBed.configureTestingModule({ providers: [...appConfig.providers] });
    const copy = vi.spyOn(TestBed.inject(ClipboardService), 'copy').mockResolvedValue(true);

    await expect(TestBed.inject(COPY_HANDLER)('mu')).resolves.toBe(true);

    expect(copy).toHaveBeenCalledExactlyOnceWith('mu');
  });

  it('adds the server rendering on the server', () => {
    expect(config.providers.length).toBeGreaterThan(appConfig.providers.length);
  });

  it('prerenders only the wiki and renders the rest for each request', async () => {
    const prerendered = SERVER_ROUTES.filter((route) => route.renderMode === RenderMode.Prerender);

    expect(prerendered.map((route) => route.path.split('/')[0])).toEqual(Array(6).fill('wiki'));
    TestBed.configureTestingModule({
      providers: [
        { provide: WIKI_DATA_LOADER, useValue: { load: () => Promise.resolve(wikiJson()) } },
      ],
    });
    const counts: number[] = [];
    for (const route of prerendered) {
      if (!('getPrerenderParams' in route)) continue;
      const params = await TestBed.runInInjectionContext(() => route.getPrerenderParams());
      counts.push(params.length);
    }
    expect(counts).toEqual([602, 68]);
    expect(SERVER_ROUTES.at(-1)).toEqual({ path: '**', renderMode: RenderMode.Server });
    expect(SERVER_ROUTES).toContainEqual({ path: '_kit', renderMode: RenderMode.Client });
  });
});
