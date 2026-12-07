import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SeoService, ViewportService, problemInterceptor } from '@core';
import { render, screen } from '@testing-library/angular';
import { buildContentPage, buildProblemDetail } from '../../../testing/factories';
import { LegalPage } from './legal.page';

const page = buildContentPage({
  title: 'Reglas del servidor',
  updatedAt: '2026-11-30T00:00:00Z',
  toc: [{ id: 'sanciones', text: 'Sanciones', level: 2 }],
  bodyHtml: '<h2 id="sanciones">Sanciones</h2><p>Escalera.</p>',
});

async function show({ wide = true } = {}) {
  const setNotFound = vi.fn();
  const view = await render(LegalPage, {
    inputs: { slug: 'reglas', heading: 'Reglas' },
    providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
      { provide: ViewportService, useValue: { atLeast: () => signal(wide) } },
      { provide: SeoService, useValue: { setNotFound } },
    ],
  });
  const answer = async (body: object, status = 200) => {
    TestBed.inject(HttpTestingController)
      .expectOne('/api/pages/reglas')
      .flush(body, { status, statusText: 'x' });
    await view.fixture.whenStable();
    view.fixture.detectChanges();
  };
  return { ...view, answer, setNotFound };
}

const title = (): string => screen.getByRole('heading', { level: 1 }).textContent.trim();

describe('LegalPage', () => {
  it('shows the title of the route and twelve lines while it loads', async () => {
    const { container } = await show();

    expect(title()).toBe('Reglas');
    expect(container.querySelectorAll('mu-skeleton .piece')).toHaveLength(12);
  });

  it('shows the document with its path, its date and its index', async () => {
    const { container, answer, setNotFound } = await show();

    await answer(page);

    expect(title()).toBe('Reglas del servidor');
    expect(container.textContent.replace(/\s+/g, ' ')).toContain(
      'Última actualización: 30 de noviembre de 2026',
    );
    expect(screen.getByRole('link', { name: 'Inicio' })).toBeTruthy();
    expect(screen.getByRole('navigation', { name: 'En esta página' })).toBeTruthy();
    expect(container.querySelector('details')).toBeNull();
    expect(screen.getByRole('heading', { level: 2, name: 'Sanciones' }).id).toBe('sanciones');
    expect(setNotFound).not.toHaveBeenCalled();
  });

  it('folds the index when narrow', async () => {
    const { container, answer } = await show({ wide: false });

    await answer(page);

    expect(container.querySelector('details summary')?.textContent.trim()).toBe('En esta página');
  });

  it('is the not found page when the document does not exist', async () => {
    const { answer, setNotFound } = await show();

    await answer(buildProblemDetail({ status: 404, code: 'not-found' }), 404);

    expect(title()).toBe('Página no encontrada');
    expect(setNotFound).toHaveBeenCalled();
  });

  it('keeps its title when the document fails', async () => {
    const { answer, setNotFound } = await show();

    await answer(buildProblemDetail(), 500);

    expect(title()).toBe('Reglas');
    expect(screen.getByRole('alert')).toBeTruthy();
    expect(setNotFound).not.toHaveBeenCalled();
  });
});
