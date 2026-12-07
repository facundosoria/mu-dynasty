import { signal } from '@angular/core';
import { Router, provideRouter } from '@angular/router';
import { MotionService } from '@shared/motion';
import { fireEvent, render, screen } from '@testing-library/angular';
import { buildAnnouncement, buildLink } from '../../../testing/factories';
import { fakeStores } from '../stores.testing';
import { AnnouncementBar } from './announcement-bar';

const { localStorage } = globalThis;
const HOUR_MS = 3_600_000;

async function show(world: Parameters<typeof fakeStores>[0] = {}, reduced = false) {
  const stores = fakeStores(world);
  const view = await render(AnnouncementBar, {
    providers: [
      provideRouter([{ path: '**', children: [] }]),
      { provide: MotionService, useValue: { reduced: signal(reduced) } },
      ...stores.providers,
    ],
  });
  const text = (): string =>
    view.container.querySelector('.text')?.textContent.replace(/\s+/g, ' ').trim() ?? '';
  return { ...view, ...stores, text };
}

describe('AnnouncementBar', () => {
  beforeEach(() => {
    localStorage.clear();
  });
  // Test files share the storage of the process.
  afterEach(() => {
    localStorage.clear();
  });

  it('announces the opening with its date, the days left and a way to register', async () => {
    const { text } = await show();

    expect(screen.getByRole('complementary', { name: 'Aviso del sitio' })).toBeTruthy();
    expect(text()).toBe(
      '◆ Gran apertura: 15 de enero, 21:00 (ARG) · faltan 46 días · Pre-registrate',
    );
    expect(screen.getByRole('link', { name: 'Pre-registrate' }).getAttribute('href')).toBe(
      '/registro',
    );
  });

  it('names which notice it draws, for the script that hides it before the first paint', async () => {
    await show();

    expect(screen.getByRole('complementary').getAttribute('data-notice')).toBe('launch-2027-01');
  });

  it('gives no date while it is not confirmed', async () => {
    const { text } = await show({ confirmed: false });

    expect(text()).toBe('◆ Gran apertura: fecha a confirmar · Pre-registrate');
  });

  it.each([
    [2 * HOUR_MS, 'es hoy'],
    [23 * HOUR_MS, 'falta 1 día'],
  ])('with less than a day left (%i ms) says «%s»', async (left, ending) => {
    const { text } = await show({ left });

    expect(text()).toContain(ending);
  });

  it('closes, and remembers which notice was closed', async () => {
    const { fixture } = await show();

    fireEvent.click(screen.getByRole('button', { name: 'Cerrar aviso' }));
    fixture.detectChanges();
    await fixture.whenStable();

    expect(screen.queryByRole('complementary')).toBeNull();
    expect(localStorage.getItem('mu:preferences')).toContain('launch-2027-01');
  });

  it('goes by itself once the server opens', async () => {
    const { launch, fixture } = await show();

    launch.phase.set('live');
    fixture.detectChanges();
    await fixture.whenStable();

    expect(screen.queryByRole('complementary')).toBeNull();
  });

  it('keeps its room out of sight, with reduced motion, until the player moves on', async () => {
    const { launch, fixture, container } = await show({}, true);
    const bar = () => container.querySelector('aside');

    launch.phase.set('live');
    fixture.detectChanges();
    await fixture.whenStable();

    expect(bar()?.classList.contains('spent')).toBe(true);

    await fixture.debugElement.injector.get(Router).navigateByUrl('/ranking');
    fixture.detectChanges();
    await fixture.whenStable();

    expect(bar()).toBeNull();
  });

  it('gives its room back at once, with reduced motion, when the player closes it', async () => {
    const { fixture, container } = await show({}, true);

    fireEvent.click(screen.getByRole('button', { name: 'Cerrar aviso' }));
    fixture.detectChanges();
    await fixture.whenStable();

    expect(container.querySelector('aside')).toBeNull();
  });

  it('stays closed for that notice and comes back for another one', async () => {
    localStorage.setItem('mu:preferences', '{"dismissedAnnouncementId":"launch-2027-01"}');
    const { site, fixture, text } = await show();
    expect(screen.queryByRole('complementary')).toBeNull();

    site.announcement.set(
      buildAnnouncement({
        id: 'maintenance',
        kind: 'maintenance',
        text: 'Volvemos pronto.',
        link: null,
      }),
    );
    fixture.detectChanges();

    expect(text()).toBe('◆ Volvemos pronto.');
    expect(screen.queryByRole('link')).toBeNull();
  });

  it('opens a link that leaves the site in another tab', async () => {
    await show({
      announcement: buildAnnouncement({
        kind: 'event',
        text: 'Torneo.',
        link: buildLink({ label: 'Detalles', href: 'https://example.com/torneo' }),
      }),
    });

    const link = screen.getByRole('link', { name: /Detalles/ });
    expect(link.getAttribute('href')).toBe('https://example.com/torneo');
    expect(link.getAttribute('target')).toBe('_blank');
  });

  it.each([
    ['there is no notice', { announcement: null }],
    ['the date of the opening is unknown', { opensAt: null }],
    ['the server has already opened', { phase: 'live' as const }],
  ])('draws nothing when %s', async (_case, world) => {
    const { container } = await show(world);

    expect(container.textContent.trim()).toBe('');
  });
});
