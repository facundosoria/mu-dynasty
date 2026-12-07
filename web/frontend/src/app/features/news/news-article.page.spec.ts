import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DeferBlockBehavior, DeferBlockState, TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SeoService, problemInterceptor } from '@core';
import type { NewsArticle } from '@data-access/models';
import { fireEvent, screen, within } from '@testing-library/angular';
import {
  buildLink,
  buildNewsArticle,
  buildNewsSummary,
  buildProblemDetail,
} from '../../../testing/factories';
import { NewsArticlePage } from './news-article.page';

async function show(slug = 'anunciamos-la-gran-apertura') {
  TestBed.configureTestingModule({
    deferBlockBehavior: DeferBlockBehavior.Manual,
    providers: [
      provideRouter(
        [{ path: 'noticias/:slug', component: NewsArticlePage }],
        withComponentInputBinding(),
      ),
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const seo = TestBed.inject(SeoService);
  const set = vi.spyOn(seo, 'set');
  const setNotFound = vi.spyOn(seo, 'setNotFound');
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(`/noticias/${slug}`);
  const settle = async (): Promise<void> => {
    TestBed.tick();
    await harness.fixture.whenStable();
    harness.detectChanges();
  };
  TestBed.tick();
  const answer = async (article: Partial<NewsArticle> = {}) => {
    http.expectOne(`/api/news/${slug}`).flush(buildNewsArticle(article));
    await settle();
  };
  const fail = async (status: number) => {
    http
      .expectOne(`/api/news/${slug}`)
      .flush(buildProblemDetail({ status, code: status === 404 ? 'not-found' : 'unexpected' }), {
        status,
        statusText: 'Error',
      });
    await settle();
  };
  const showRelated = async () => {
    for (const block of await harness.fixture.getDeferBlocks()) {
      await block.render(DeferBlockState.Complete);
    }
    await settle();
  };
  return { http, harness, settle, answer, fail, showRelated, set, setNotFound };
}

describe('NewsArticlePage', () => {
  it('shows the note and describes it to search engines', async () => {
    const { answer, set } = await show();

    await answer({ bodyHtml: '<h2 id="uno">Qué trae</h2><p>Texto.</p>', readingMinutes: 4 });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Anunciamos la gran apertura' }),
    ).toBeTruthy();
    expect(screen.getByRole('heading', { level: 2, name: 'Qué trae' })).toBeTruthy();
    expect(screen.getByText('4 min de lectura')).toBeTruthy();
    const trail = screen.getByRole('navigation', { name: 'Ruta de navegación' });
    expect(within(trail).getByRole('link', { name: 'Noticias' }).getAttribute('href')).toBe(
      '/noticias',
    );
    expect(TestBed.inject(Title).getTitle()).toBe('Anunciamos la gran apertura · MU Dynasty');
    expect(set).toHaveBeenLastCalledWith({
      description: buildNewsArticle().excerpt,
      image: '/img/news/gran-apertura.avif',
      canonical: '/noticias/anunciamos-la-gran-apertura',
      jsonLd: {
        '@context': 'https://schema.org',
        '@type': 'NewsArticle',
        headline: 'Anunciamos la gran apertura',
        datePublished: '2026-12-01T15:00:00Z',
        image: ['http://localhost:4000/img/news/gran-apertura.avif'],
        description: buildNewsArticle().excerpt,
        publisher: { '@type': 'Organization', name: 'MU Dynasty' },
      },
    });
  });

  it('keeps one heading from the first draw, for the focus that lands on it', async () => {
    const { answer } = await show();
    const first = screen.getByRole('heading', { level: 1, name: 'Noticia' });

    await answer();

    const heading = screen.getByRole('heading', { level: 1, name: 'Anunciamos la gran apertura' });
    expect(heading).toBe(first);
    expect(screen.getAllByRole('heading', { level: 1 })).toHaveLength(1);
  });

  it('leaves the image out when the note has no cover', async () => {
    const { answer, set } = await show();

    await answer({ cover: null });

    expect(screen.queryByRole('img')).toBeNull();
    const meta = set.mock.lastCall?.[0];
    expect(meta).not.toHaveProperty('image');
    expect(meta?.jsonLd).not.toHaveProperty('image');
  });

  it('draws the button of the note, followed by the router', async () => {
    const { answer } = await show();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    await answer({ callToAction: buildLink({ label: 'Pre-registrarme', href: '/registro' }) });
    const action = screen.getByRole('link', { name: 'Pre-registrarme' });
    fireEvent.click(action);

    expect(action.getAttribute('href')).toBe('/registro');
    expect(navigate).toHaveBeenCalled();
  });

  it('opens a button that leaves the site apart', async () => {
    const { answer } = await show();

    await answer({ callToAction: buildLink({ label: 'Ver', href: 'https://example.com/x' }) });

    const action = screen.getByRole('link', { name: 'Ver' });
    expect(action.getAttribute('href')).toBe('https://example.com/x');
    expect(action.getAttribute('target')).toBe('_blank');
  });

  it('has no button and no related section when there is neither', async () => {
    const { answer, harness } = await show();

    await answer({ callToAction: null, related: [] });

    expect(screen.queryByRole('link', { name: 'Pre-registrarme' })).toBeNull();
    expect(await harness.fixture.getDeferBlocks()).toHaveLength(0);
    expect(screen.queryByRole('heading', { name: 'Notas relacionadas' })).toBeNull();
    expect(screen.getByRole('link', { name: 'Volver a noticias' }).getAttribute('href')).toBe(
      '/noticias',
    );
  });

  it('lists the related notes once they come into view', async () => {
    const { answer, showRelated } = await show();
    await answer({ related: [buildNewsSummary({ slug: 'otra', title: 'Otra nota' })] });

    await showRelated();

    expect(screen.getByRole('heading', { level: 2, name: 'Notas relacionadas' })).toBeTruthy();
    expect(screen.getByRole('heading', { level: 3, name: 'Otra nota' })).toBeTruthy();
  });

  it('answers as a missing page for a note that does not exist', async () => {
    const { fail, setNotFound } = await show('no-existe');

    await fail(404);

    expect(setNotFound).toHaveBeenCalled();
    expect(screen.getByRole('heading', { level: 1 }).textContent).toContain('niebla');
    expect(screen.getByText('Esa noticia no existe o se quitó.')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Ver todas las noticias' }).getAttribute('href')).toBe(
      '/noticias',
    );
  });

  it('does not ask the API for something that is not a slug', async () => {
    const { http, settle, setNotFound } = await show('No%20es');

    await settle();

    http.expectNone(() => true);
    expect(setNotFound).toHaveBeenCalled();
    expect(screen.getByText('Esa noticia no existe o se quitó.')).toBeTruthy();
  });

  it('shows the default error for any other failure', async () => {
    const { fail, setNotFound } = await show();

    await fail(500);

    expect(screen.getByRole('alert').textContent).toContain('Algo salió mal');
    expect(setNotFound).not.toHaveBeenCalled();
  });
});
