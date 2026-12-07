import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { ViewportService } from '@core';
import { LaunchStore } from '@data-access/launch';
import { SiteStore } from '@data-access/site';
import { render, screen } from '@testing-library/angular';
import { of } from 'rxjs';
import {
  buildContentPage,
  buildEventSchedule,
  buildFaq,
  buildServerInfo,
} from '../../../testing/factories';
import { InformationPage } from './information.page';
import { INFORMATION_SECTIONS } from './information-sections';

const TITLES = INFORMATION_SECTIONS.map(({ title }) => title);

const ANSWERS: Record<string, object> = {
  '/api/server/info': buildServerInfo(),
  '/api/events': buildEventSchedule(),
  '/api/pages/sistema': buildContentPage({ slug: 'sistema', bodyHtml: '<p>Propio.</p>' }),
  '/api/pages/reglas': buildContentPage({ bodyHtml: '<ol><li>Una cuenta.</li></ol>' }),
  '/api/faq': buildFaq(),
};

async function show({ wide = true, fragment = null as string | null } = {}) {
  const scroll = vi.fn();
  // jsdom lays nothing out, so it has no scrolling either.
  Element.prototype.scrollIntoView = scroll;
  const view = await render(InformationPage, {
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: ActivatedRoute, useValue: { fragment: of(fragment) } },
      { provide: ViewportService, useValue: { atLeast: () => signal(wide) } },
      { provide: LaunchStore, useValue: { now: signal(0) } },
      { provide: SiteStore, useValue: { community: signal(null) } },
    ],
  });
  const settle = async () => {
    for (const request of TestBed.inject(HttpTestingController).match(() => true)) {
      request.flush(ANSWERS[request.request.url] ?? {});
    }
    await view.fixture.whenStable();
    view.fixture.detectChanges();
  };
  return { ...view, scroll, settle };
}

const headings = (): string[] =>
  screen.getAllByRole('heading', { level: 2, hidden: true }).map((h) => h.textContent.trim());

const open = (container: Element): string[] =>
  [...container.querySelectorAll('.section')]
    .filter((section) => section.querySelector<HTMLDetailsElement>('details')?.open)
    .map((section) => section.id);

describe('InformationPage', () => {
  it('shows the seven sections with their anchors and an index when wide', async () => {
    const { container, settle } = await show();
    await settle();

    expect(headings()).toEqual(TITLES);
    expect([...container.querySelectorAll('section.section')].map((s) => s.id)).toEqual(
      INFORMATION_SECTIONS.map(({ id }) => id),
    );
    expect(screen.getByRole('navigation', { name: 'Secciones de la página' })).toBeTruthy();
    expect(container.querySelector('section.section details')).toBeNull();
    expect(screen.getByRole('link', { name: 'Crear cuenta' }).getAttribute('href')).toBe(
      '/registro',
    );
  });

  it('folds each section when narrow, with only the first one open', async () => {
    const { container } = await show({ wide: false });

    expect(screen.queryByRole('navigation', { name: 'Secciones de la página' })).toBeNull();
    expect(container.querySelectorAll('.section > mu-disclosure')).toHaveLength(7);
    expect(open(container)).toEqual(['rates']);
  });

  it('also opens the section of the anchor and brings it into view', async () => {
    const { container, scroll, settle } = await show({ wide: false, fragment: 'eventos' });

    expect(open(container)).toEqual(['rates', 'eventos']);
    expect(scroll).not.toHaveBeenCalled();
    await settle();

    expect(scroll).toHaveBeenCalledTimes(1);
    expect(scroll.mock.contexts[0]).toBe(container.querySelector('#eventos'));
  });

  it('keeps the titles and the final button when every section fails', async () => {
    const view = await show();
    for (const request of TestBed.inject(HttpTestingController).match(() => true)) {
      request.flush(null, { status: 500, statusText: 'x' });
    }
    await view.fixture.whenStable();
    view.fixture.detectChanges();

    expect(headings()).toEqual(TITLES);
    expect(screen.getAllByRole('alert').length).toBeGreaterThan(0);
    expect(screen.getByRole('link', { name: 'Crear cuenta' })).toBeTruthy();
  });
});
