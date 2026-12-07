import { signal } from '@angular/core';
import type { ViewState } from '@shared/util';
import { fireEvent, render, screen } from '@testing-library/angular';
import { buildProblemDetail } from '../../../../testing/factories';
import { AsyncView } from './async-view';
import {
  EmptyTemplate,
  ErrorTemplate,
  LoadingTemplate,
  OfflineTemplate,
  ReadyTemplate,
} from './templates';

const IMPORTS = [
  AsyncView,
  ReadyTemplate,
  LoadingTemplate,
  EmptyTemplate,
  ErrorTemplate,
  OfflineTemplate,
];

const BASIC = `<ng-template [muReady]="state()" let-news><p>{{ news.title }}</p></ng-template>
  <ng-template muLoading><p>Cargando noticias</p></ng-template>
  <ng-template muEmpty><p>Todavía no hay noticias</p></ng-template>`;

const CUSTOM = `${BASIC}
  <ng-template muError let-problem><p>Error propio: {{ problem.code }}</p></ng-template>
  <ng-template muOffline><p>Sin red propia</p></ng-template>`;

interface News {
  readonly title: string;
}

const wire = buildProblemDetail();
const problem = {
  kind: 'unexpected',
  status: wire.status,
  code: wire.code,
  title: wire.title,
  detail: 'Probá de nuevo.',
  traceId: wire.traceId ?? null,
  fieldErrors: [],
  retryAfterSeconds: null,
  extensions: {},
} as const;

const ready = (title: string, refreshing = false): ViewState<News> => ({
  status: 'ready',
  value: { title },
  refreshing,
});

async function show(initial: ViewState<News>, content = BASIC, attributes = '') {
  const state = signal(initial);
  const retry = vi.fn();
  const view = await render(
    `<mu-async-view [state]="state()" ${attributes} (retry)="retry()">${content}</mu-async-view>`,
    { imports: IMPORTS, componentProperties: { state, retry } },
  );
  const host = view.container.querySelector('mu-async-view');
  if (!host) throw new Error('The view was not drawn');
  const set = (next: ViewState<News>): void => {
    state.set(next);
    view.fixture.detectChanges();
  };
  return { host, set, retry };
}

describe('AsyncView', () => {
  it('shows the loading template and says the region is busy', async () => {
    const { host } = await show({ status: 'loading' });

    expect(screen.getByText('Cargando noticias')).toBeTruthy();
    expect(host.getAttribute('aria-busy')).toBe('true');
  });

  it('shows the empty template', async () => {
    const { host } = await show({ status: 'empty' });

    expect(screen.getByText('Todavía no hay noticias')).toBeTruthy();
    expect(host.getAttribute('aria-busy')).toBe('false');
  });

  it('hands the value to the ready template', async () => {
    await show(ready('Gran apertura'));

    expect(screen.getByText('Gran apertura')).toBeTruthy();
  });

  it('keeps the content while it refreshes, without the skeleton', async () => {
    const { host, set } = await show(ready('Gran apertura'));
    const shown = screen.getByText('Gran apertura');

    set(ready('Gran apertura', true));

    expect(screen.getByText('Gran apertura')).toBe(shown);
    expect(screen.queryByText('Cargando noticias')).toBeNull();
    expect(host.getAttribute('aria-busy')).toBe('true');

    set(ready('Parche 2'));

    // The same view, with the new value.
    expect(screen.getByText('Parche 2')).toBe(shown);
    expect(host.getAttribute('aria-busy')).toBe('false');
  });

  it('has an error of its own, with the texts of the problem and the support code', async () => {
    const { retry } = await show({ status: 'error', problem });

    const alert = screen.getByRole('alert');
    expect(alert.textContent).toContain(problem.title);
    expect(alert.textContent).toContain('Probá de nuevo.');
    expect(alert.textContent).toContain(problem.traceId);
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));

    expect(retry).toHaveBeenCalledTimes(1);
  });

  it('lets the page word the default error', async () => {
    await show(
      { status: 'error', problem },
      BASIC,
      'errorTitle="No pudimos traer las noticias" errorAction="Volvé en un rato."',
    );

    const alert = screen.getByRole('alert');
    expect(alert.textContent).toContain('No pudimos traer las noticias');
    expect(alert.textContent).toContain('Volvé en un rato.');
  });

  it('has an offline state of its own, which can be retried', async () => {
    const { retry } = await show({ status: 'offline' });

    expect(screen.getByRole('status').textContent).toContain('Sin conexión');
    expect(screen.getByRole('status').textContent).toContain('Reintentamos solos');
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));

    expect(retry).toHaveBeenCalledTimes(1);
  });

  it('prefers the error and offline templates of the page', async () => {
    const { set } = await show({ status: 'error', problem }, CUSTOM);
    expect(screen.getByText('Error propio: unexpected')).toBeTruthy();

    set({ status: 'offline' });

    expect(screen.getByText('Sin red propia')).toBeTruthy();
    expect(screen.queryByRole('button')).toBeNull();
  });

  it.each([{ status: 'loading' }, { status: 'empty' }, ready('x')] as const)(
    'shows nothing for %o without a template',
    async (state) => {
      const { host } = await show(state, '');

      expect(host.textContent.trim()).toBe('');
    },
  );
});
