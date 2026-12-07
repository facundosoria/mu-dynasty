import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { problemInterceptor } from '@core';
import type { NewsPage } from '@data-access/models';
import { fireEvent, screen, within } from '@testing-library/angular';
import {
  buildCommunity,
  buildNewsPage,
  buildNewsSummary,
  buildProblemDetail,
  buildSiteSettings,
} from '../../../testing/factories';
import { NewsListPage } from './news-list.page';

const notes = (from: number, count: number, featured = 0) =>
  Array.from({ length: count }, (_, index) =>
    buildNewsSummary({
      slug: `nota-${String(from + index)}`,
      title: `Nota ${String(from + index)}`,
      featured: from + index === featured,
    }),
  );

async function show(url = '/noticias') {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([{ path: 'noticias', component: NewsListPage }]),
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  const settle = async (): Promise<void> => {
    TestBed.tick();
    await harness.fixture.whenStable();
    harness.detectChanges();
  };
  const site = (): void => {
    http.expectOne('/api/site').flush(buildSiteSettings({ community: buildCommunity() }));
  };
  /** The one request for news that is waiting, with the parameters it was sent with. */
  const pending = () => http.expectOne((request) => request.url === '/api/news');
  const answer = async (page: Partial<NewsPage>) => {
    const request = pending();
    request.flush(buildNewsPage(page));
    await settle();
    return Object.fromEntries(
      request.request.params.keys().map((key) => [key, request.request.params.get(key)]),
    );
  };
  const fail = async () => {
    pending().flush(buildProblemDetail(), { status: 500, statusText: 'Error' });
    await settle();
  };
  TestBed.tick();
  site();
  const chip = (name: string) => screen.getByRole('button', { name, pressed: false });
  const press = async (button: HTMLElement) => {
    fireEvent.click(button);
    await Promise.resolve();
    TestBed.tick();
  };
  const titles = () =>
    screen.queryAllByRole('heading', { level: 2 }).map((heading) => heading.textContent.trim());
  const location = () => TestBed.inject(Router).url;
  return { http, answer, fail, settle, chip, press, titles, location };
}

describe('NewsListPage', () => {
  it('puts the featured note first and the others in a grid', async () => {
    const { answer, titles } = await show();

    const params = await answer({ items: notes(1, 3, 2), totalItems: 3 });

    expect(params).toEqual({ page: '1', size: '12' });
    expect(screen.getByRole('heading', { level: 1, name: 'Noticias' })).toBeTruthy();
    expect(titles()).toEqual(['Nota 2', 'Nota 1', 'Nota 3']);
    expect(within(screen.getByRole('list')).getAllByRole('listitem')).toHaveLength(2);
  });

  it('has one filter on, and writes the category to the URL', async () => {
    const { answer, chip, press, titles, location } = await show();
    await answer({ items: notes(1, 2, 1) });
    expect(screen.getByRole('button', { name: 'Todas', pressed: true })).toBeTruthy();

    await press(chip('Eventos'));
    const params = await answer({ items: notes(5, 2, 5) });

    expect(params).toEqual({ category: 'eventos', page: '1', size: '12' });
    expect(location()).toBe('/noticias?categoria=eventos');
    expect(screen.getByRole('button', { name: 'Eventos', pressed: true })).toBeTruthy();
    expect(screen.getAllByRole('button', { pressed: true })).toHaveLength(1);
    // Filtered, no note is set apart.
    expect(titles()).toEqual(['Nota 5', 'Nota 6']);
    expect(within(screen.getByRole('list')).getAllByRole('listitem')).toHaveLength(2);
  });

  it('keeps the filter on when it is pressed again', async () => {
    const { answer, press, http } = await show('/noticias?categoria=parches');
    const params = await answer({ items: notes(1, 1) });

    await press(screen.getByRole('button', { name: 'Parches', pressed: true }));

    expect(params).toMatchObject({ category: 'parches' });
    expect(screen.getByRole('button', { name: 'Parches', pressed: true })).toBeTruthy();
    http.expectNone((request) => request.url === '/api/news');
  });

  it('adds the next page below, and starts over with another filter', async () => {
    const { answer, chip, press, titles, location } = await show();
    await answer({ items: notes(1, 12, 1), totalItems: 14, totalPages: 2 });

    await press(screen.getByRole('button', { name: 'Cargar más noticias' }));
    // What there was stays while the next page is on its way.
    expect(titles()).toHaveLength(12);
    const second = await answer({
      page: 2,
      items: [...notes(12, 1), ...notes(13, 2)],
      totalItems: 14,
      totalPages: 2,
    });

    expect(second).toEqual({ page: '2', size: '12' });
    expect(titles()).toHaveLength(14);
    expect(screen.getByText('Se cargaron 2 noticias más')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Cargar más noticias' })).toBeNull();
    expect(location()).toBe('/noticias');

    await press(chip('Novedades'));
    const filtered = await answer({ items: notes(30, 1) });

    expect(filtered).toEqual({ category: 'novedades', page: '1', size: '12' });
    expect(titles()).toEqual(['Nota 30']);
  });

  it('keeps what it has when the next page fails, and retries that page', async () => {
    const { answer, fail, press, titles } = await show();
    await answer({ items: notes(1, 12, 1), totalItems: 13, totalPages: 2 });

    await press(screen.getByRole('button', { name: 'Cargar más noticias' }));
    await fail();

    expect(titles()).toHaveLength(12);
    const alert = screen.getByRole('alert');
    expect(alert.textContent).toContain('No pudimos cargar más noticias');
    expect(screen.queryByRole('button', { name: 'Cargar más noticias' })).toBeNull();

    await press(within(alert).getByRole('button', { name: 'Reintentar' }));
    const retried = await answer({ page: 2, items: notes(13, 1), totalItems: 13, totalPages: 2 });

    expect(retried).toMatchObject({ page: '2' });
    expect(titles()).toHaveLength(13);
    expect(screen.getByText('Se cargó 1 noticia más')).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('shows the default error when the first page fails', async () => {
    const { fail } = await show();

    await fail();

    expect(screen.getByRole('alert').textContent).toContain('Algo salió mal');
    expect(screen.getByRole('button', { name: 'Reintentar' })).toBeTruthy();
  });

  it('sends to Discord when there is no news at all', async () => {
    const { answer } = await show();

    await answer({ items: [], totalItems: 0, totalPages: 0 });

    expect(screen.getByText('Todavía no hay noticias')).toBeTruthy();
    const discord = screen.getByRole('link', { name: 'Seguinos en Discord' });
    expect(discord.getAttribute('href')).toBe(buildCommunity().discordUrl);
  });

  it('offers every note when a category has none, and clears the filter', async () => {
    const { answer, press, location } = await show('/noticias?categoria=mantenimiento');
    await answer({ items: [], totalItems: 0, totalPages: 0 });
    expect(screen.getByText('No hay noticias en esta categoría')).toBeTruthy();

    await press(screen.getByRole('button', { name: 'Ver todas' }));
    const params = await answer({ items: notes(1, 1) });

    expect(params).toEqual({ page: '1', size: '12' });
    expect(location()).toBe('/noticias');
  });
});
