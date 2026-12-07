import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { DeferBlockBehavior, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { APP_ENV, ViewportService } from '@core';
import type { Downloads, Faq, Features } from '@data-access/models';
import { SiteStore } from '@data-access/site';
import { MotionService } from '@shared/motion';
import { render, screen } from '@testing-library/angular';
import {
  buildCommunity,
  buildDownloadFile,
  buildDownloads,
  buildFaq,
  buildFaqItem,
  buildFeatures,
} from '../../../testing/factories';
import { DownloadsPage } from './downloads.page';

interface World {
  readonly downloads?: Downloads;
  readonly faq?: Faq;
  readonly features?: Features | null;
  readonly community?: boolean;
  readonly fails?: boolean;
}

const WITH_LAUNCHER = buildDownloads({
  patch: buildDownloadFile({ kind: 'patch', name: 'Parche', version: '1.0.1' }),
  launcher: buildDownloadFile({ kind: 'launcher', name: 'Launcher' }),
});

async function show({
  downloads = buildDownloads(),
  faq = buildFaq({ items: [buildFaqItem({ topic: 'descargas' })] }),
  features = buildFeatures(),
  community = true,
  fails = false,
}: World = {}) {
  const view = await render(DownloadsPage, {
    deferBlockBehavior: DeferBlockBehavior.Playthrough,
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: APP_ENV, useValue: { siteOrigin: 'http://localhost' } },
      { provide: MotionService, useValue: { finePointer: signal(true) } },
      { provide: ViewportService, useValue: { atLeast: () => signal(true) } },
      {
        provide: SiteStore,
        useValue: {
          features: signal(features),
          community: signal(community ? buildCommunity() : null),
        },
      },
    ],
  });
  const settle = async (): Promise<void> => {
    for (const request of TestBed.inject(HttpTestingController).match(() => true)) {
      if (fails) request.flush(null, { status: 500, statusText: 'Server Error' });
      else request.flush(request.request.url === '/api/faq' ? faq : downloads);
    }
    await view.fixture.whenStable();
    view.fixture.detectChanges();
  };
  return { ...view, settle };
}

const EXTERNAL = '(se abre en otra pestaña)';

/** The names of the links drawn as the filled button. */
const filled = (): string[] =>
  screen
    .getAllByRole('link')
    .filter((link) => link.getAttribute('data-variant') === 'primary')
    .map((link) => link.textContent.replace(EXTERNAL, '').replace(/\s+/g, ' ').trim());

const headings = (level: number): string[] =>
  screen.getAllByRole('heading', { level }).map((heading) => heading.textContent.trim());

describe('DownloadsPage', () => {
  it('keeps the shape of the card and of five requirements while it loads', async () => {
    const { container } = await show();

    expect(screen.getByRole('heading', { level: 1, name: 'Descargas' })).toBeTruthy();
    expect(container.querySelectorAll('mu-downloads-skeleton .requirements .piece')).toHaveLength(
      5,
    );
  });

  it('has the full client as its one main action, without patch or launcher', async () => {
    const { settle } = await show();

    await settle();

    expect(filled()).toEqual(['Descargar cliente completo']);
    expect(headings(2)).toEqual([
      'Cliente completo',
      'Requisitos',
      'Cómo instalarlo',
      'Problemas comunes',
      '¿No funciona? Escribinos en Discord',
    ]);
  });

  it('gives the main action to the launcher when the site offers it', async () => {
    const { settle } = await show({
      downloads: WITH_LAUNCHER,
      features: buildFeatures({ launcher: true }),
    });

    await settle();

    expect(filled()).toEqual(['Descargar launcher']);
    expect(headings(2).slice(0, 3)).toEqual(['Cliente completo', 'Parche', 'Launcher']);
  });

  it.each([
    ['the feature is off', buildFeatures({ launcher: false })],
    ['the settings did not answer', null],
  ])('hides the launcher while %s', async (_case, features) => {
    const { settle } = await show({ downloads: WITH_LAUNCHER, features });

    await settle();

    expect(filled()).toEqual(['Descargar cliente completo']);
    expect(headings(2)).not.toContain('Launcher');
  });

  it('walks through the installation and ends at the account and at Discord', async () => {
    const { settle } = await show();

    await settle();

    expect(headings(3)).toEqual(
      expect.arrayContaining(['Descargá', 'Descomprimí', 'Ejecutá', 'Entrá']),
    );
    expect(screen.getByText(/C:\\Juegos\\MU Dynasty/)).toBeTruthy();
    const account = screen.getByRole('link', { name: '¿Todavía no tenés cuenta? Creala acá' });
    expect(account.getAttribute('href')).toBe('/registro');
    const discord = screen.getByRole('link', { name: /Abrir Discord/ });
    expect(discord.getAttribute('href')).toBe(buildCommunity().discordUrl);
  });

  it('leaves the common problems out when there are none', async () => {
    const { settle } = await show({ faq: buildFaq({ items: [] }) });

    await settle();

    expect(screen.queryByRole('heading', { name: 'Problemas comunes' })).toBeNull();
  });

  it('offers no way to Discord while the address is unknown', async () => {
    const { settle } = await show({ community: false });

    await settle();

    expect(screen.queryByRole('link', { name: /Abrir Discord/ })).toBeNull();
  });

  it('keeps the steps and the help when the downloads fail', async () => {
    const { settle } = await show({ fails: true });

    await settle();

    expect(screen.getAllByRole('button', { name: 'Reintentar' }).length).toBeGreaterThan(0);
    expect(screen.queryByRole('link', { name: /Descargar cliente/ })).toBeNull();
    expect(screen.getByRole('heading', { level: 2, name: 'Cómo instalarlo' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Abrir Discord/ })).toBeTruthy();
  });
});
