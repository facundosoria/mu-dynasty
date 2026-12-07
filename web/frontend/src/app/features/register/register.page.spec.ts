import { signal } from '@angular/core';
import { DeferBlockState } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { APP_ENV, ScriptLoaderService } from '@core';
import { AccountsService } from '@data-access/accounts';
import { LaunchStore } from '@data-access/launch';
import type { SitePhase, SiteSettings } from '@data-access/models';
import { SiteStore } from '@data-access/site';
import type { ViewState } from '@shared/util';
import { fireEvent, render, screen } from '@testing-library/angular';
import { buildFeatures, buildSiteSettings } from '../../../testing/factories';
import { RegisterForm } from './components/register-form/register-form';
import { RegisterPage } from './register.page';
import routes from './register.routes';

const ready = (settings = buildSiteSettings()): ViewState<SiteSettings> => ({
  status: 'ready',
  value: settings,
  refreshing: false,
});

async function show(world: { phase?: SitePhase; site?: ViewState<SiteSettings> } = {}) {
  const reload = vi.fn();
  const load = vi.fn(() => new Promise<void>(() => undefined));
  const view = await render(RegisterPage, {
    deferBlockStates: DeferBlockState.Complete,
    providers: [
      provideRouter([]),
      { provide: APP_ENV, useValue: { siteOrigin: 'http://localhost' } },
      { provide: ScriptLoaderService, useValue: { load } },
      { provide: AccountsService, useValue: {} },
      { provide: LaunchStore, useValue: { phase: signal(world.phase ?? 'pre-launch') } },
      {
        provide: SiteStore,
        useValue: {
          viewState: signal(world.site ?? ready()),
          community: signal(buildSiteSettings().community),
          reload,
        },
      },
    ],
  });
  await view.fixture.whenStable();
  const heading = (): string => screen.getByRole('heading', { level: 1 }).textContent.trim();
  const title = (): string => view.fixture.debugElement.injector.get(Title).getTitle();
  const page = (): Document => view.container.ownerDocument;
  return { ...view, reload, load, heading, title, page };
}

const CLOSED = ready(buildSiteSettings({ features: buildFeatures({ registration: false }) }));

describe('RegisterPage', () => {
  it('is a pre-registration before the opening', async () => {
    const { heading, title } = await show();

    expect(heading()).toBe('Pre-registro');
    expect(title()).toBe('Pre-registro · MU Dynasty');
    expect(screen.getByText(/para entrar el día de la apertura/)).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Crear cuenta' })).toBeTruthy();
  });

  it('creates accounts once the server is open', async () => {
    const { heading, title } = await show({ phase: 'live' });

    expect(heading()).toBe('Crear cuenta');
    expect(title()).toBe('Crear cuenta · MU Dynasty');
    expect(screen.queryByText(/día de la apertura/)).toBeNull();
  });

  it('says «muy pronto» while registration is off, without loading Turnstile', async () => {
    const { heading, load } = await show({ site: CLOSED });

    expect(heading()).toBe('Crear cuenta');
    expect(screen.getByText('Muy pronto')).toBeTruthy();
    expect(screen.getByRole('link', { name: /Seguinos en Discord/ }).getAttribute('href')).toBe(
      buildSiteSettings().community.discordUrl,
    );
    expect(screen.queryByRole('button', { name: 'Crear cuenta' })).toBeNull();
    expect(load).not.toHaveBeenCalled();
  });

  it('waits for the settings of the site', async () => {
    await show({ site: { status: 'loading' } });

    expect(screen.getByRole('status').textContent).toContain('Cargando el registro');
  });

  it('offers to retry when the settings cannot be had', async () => {
    const { reload } = await show({ site: { status: 'offline' } });

    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));

    expect(reload).toHaveBeenCalled();
  });

  it.each([
    ['pre-launch', 'Vas a poder entrar el día de la apertura.'],
    ['live', 'Ya podés entrar al juego.'],
  ] as const)('welcomes the new account (%s)', async (phase, promise) => {
    const { fixture, heading, page } = await show({ phase });
    const form = fixture.debugElement.query(
      (node) => node.componentInstance instanceof RegisterForm,
    );

    (form.componentInstance as RegisterForm).created.emit('korven01');
    await fixture.whenStable();

    expect(heading()).toBe('¡Listo, korven01!');
    expect(page().activeElement).toBe(screen.getByRole('heading', { level: 1 }));
    expect(page().body.textContent).toContain(promise);
    expect(screen.getByRole('link', { name: 'Descargar cliente' }).getAttribute('href')).toBe(
      '/descargas',
    );
    expect(screen.getByRole('link', { name: /Unirme al Discord/ }).getAttribute('target')).toBe(
      '_blank',
    );
    expect(screen.getAllByRole('listitem')).toHaveLength(3);
    expect(screen.queryByRole('button', { name: 'Crear cuenta' })).toBeNull();
  });

  it('closes when the server refuses the registration', async () => {
    const { fixture, heading } = await show();
    const form = fixture.debugElement.query(
      (node) => node.componentInstance instanceof RegisterForm,
    );

    (form.componentInstance as RegisterForm).closed.emit();
    await fixture.whenStable();

    expect(heading()).toBe('Crear cuenta');
    expect(screen.getByText('Muy pronto')).toBeTruthy();
  });

  it('declares its route', () => {
    expect(routes[0]).toMatchObject({
      title: 'Crear cuenta',
      data: { description: 'Creá tu cuenta de MU Dynasty · Reforge en un minuto.' },
    });
  });
});
