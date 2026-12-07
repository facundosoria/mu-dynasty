import { LINK_PRELOADER } from '@shared/ui/link';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import { OPENS_AT, type World, homeWorld } from '../../home.testing';
import { CALENDAR_FILE, Hero, openingEvent } from './hero';

async function show(world: World = {}) {
  const fakes = homeWorld(world);
  const view = await render(Hero, { providers: fakes.providers });
  const settle = async (): Promise<void> => {
    view.fixture.detectChanges();
    await view.fixture.whenStable();
  };
  return { ...fakes, ...view, settle };
}

const quickLinks = (): (string | null)[] =>
  within(screen.getByRole('navigation', { name: 'Accesos rápidos' }))
    .getAllByRole('link')
    .map((link) => link.getAttribute('href'));

const button = (name: string): HTMLElement | null => screen.queryByRole('button', { name });
const link = (name: string): HTMLElement | null => screen.queryByRole('link', { name });

describe('Hero', () => {
  it('names the site in its main heading', async () => {
    await show();

    expect(screen.getByRole('heading', { level: 1, name: 'MU Dynasty · Reforge' })).toBeTruthy();
  });

  it('shows the date, the countdown and the way to sign up before the opening', async () => {
    await show();

    expect(screen.getByRole('timer', { name: 'Falta para la apertura' })).toBeTruthy();
    expect(screen.getByText('Gran apertura')).toBeTruthy();
    expect(link('Pre-registrarme')?.getAttribute('href')).toBe('/registro');
    expect(button('Agregar al calendario')).toBeTruthy();
    expect(link('Crear cuenta')).toBeNull();
    expect(quickLinks()).toEqual([
      '/descargas',
      'https://discord.gg/ejemplo',
      'https://whatsapp.com/channel/ejemplo',
    ]);
  });

  it.each([
    ['pre-launch', 'Pre-registrarme'],
    ['live', 'Crear cuenta'],
  ] as const)(
    'fetches the registration only when its link is reached (%s)',
    async (phase, name) => {
      // A phone, where nothing can hover and a link in view would be enough.
      vi.stubGlobal('matchMedia', () => ({ matches: true }));
      const watched: Element[] = [];
      vi.stubGlobal(
        'IntersectionObserver',
        class {
          observe(element: Element): void {
            watched.push(element);
          }
          disconnect(): void {
            watched.length = 0;
          }
        },
      );
      const preload = vi.fn();
      const fakes = homeWorld({ phase });
      await render(Hero, {
        providers: [...fakes.providers, { provide: LINK_PRELOADER, useValue: { preload } }],
      });
      const register = screen.getByRole('link', { name });

      expect(watched).not.toContain(register);
      fireEvent.pointerEnter(register);
      expect(preload).toHaveBeenCalledWith('/registro');
      vi.unstubAllGlobals();
    },
  );

  it('hides the calendar while the date is not confirmed', async () => {
    await show({ confirmed: false });

    expect(button('Agregar al calendario')).toBeNull();
    expect(screen.getByRole('timer')).toBeTruthy();
  });

  it('downloads a calendar file with the opening', async () => {
    const { download } = await show();

    fireEvent.click(screen.getByRole('button', { name: 'Agregar al calendario' }));

    expect(download).toHaveBeenCalledWith(
      CALENDAR_FILE,
      'text/calendar;charset=utf-8',
      openingEvent(OPENS_AT, 'https://mu.example'),
    );
  });

  it('says the date is to be confirmed when the launch cannot be asked', async () => {
    await show({ opensAt: null, confirmed: false, launchState: 'error' });

    expect(screen.getByText('Fecha a confirmar')).toBeTruthy();
    expect(screen.queryByRole('timer')).toBeNull();
    expect(button('Agregar al calendario')).toBeNull();
    expect(link('Pre-registrarme')).toBeTruthy();
  });

  it('keeps the room of the date while it is on its way', async () => {
    const { container } = await show({ opensAt: null, launchState: 'loading' });

    expect(screen.queryByText('Fecha a confirmar')).toBeNull();
    expect(container.querySelectorAll('mu-skeleton')).toHaveLength(2);
  });

  it('offers the download and the account once the site is live', async () => {
    await show({ phase: 'live' });

    expect(screen.getByText('Sin resets.')).toBeTruthy();
    expect(screen.getByText('En línea · 184 jugadores')).toBeTruthy();
    expect(link('Descargar cliente')?.getAttribute('data-variant')).toBe('primary');
    expect(link('Crear cuenta')?.getAttribute('data-variant')).toBe('glow');
    expect(link('Pre-registrarme')).toBeNull();
    expect(screen.queryByRole('timer')).toBeNull();
    expect(quickLinks()[0]).toBe('/ranking');
  });

  it('says the state is unavailable when it cannot be asked', async () => {
    await show({ phase: 'live', server: null, serverState: 'error' });

    expect(screen.getByText('Estado no disponible')).toBeTruthy();
  });

  it('keeps the room of the state while it is on its way', async () => {
    const { container } = await show({ phase: 'live', server: null, serverState: 'loading' });

    expect(container.querySelector('mu-skeleton')).toBeTruthy();
    expect(screen.queryByText('Estado no disponible')).toBeNull();
  });

  it('leaves the community out until its addresses arrive', async () => {
    await show({ community: null });

    expect(quickLinks()).toEqual(['/descargas']);
  });

  it('changes of mode when the site opens and asks for the state again', async () => {
    const { launch, status, settle } = await show();
    expect(status.reload).not.toHaveBeenCalled();

    launch.phase.set('live');
    await settle();

    expect(link('Crear cuenta')).toBeTruthy();
    expect(status.reload).toHaveBeenCalledOnce();
  });

  it('does not take the first answer for a change of phase', async () => {
    const { launch, status, settle } = await show({ opensAt: null, launchState: 'loading' });

    launch.opensAt.set(OPENS_AT);
    launch.phase.set('live');
    await settle();

    expect(status.reload).not.toHaveBeenCalled();
  });
});

describe('openingEvent', () => {
  it('is a calendar file of one hour with the address of the site', () => {
    const lines = openingEvent(OPENS_AT, 'https://mu.example').split('\r\n');

    expect(lines[0]).toBe('BEGIN:VCALENDAR');
    expect(lines).toContain('DTSTART:20270116T000000Z');
    expect(lines).toContain('DTEND:20270116T010000Z');
    expect(lines).toContain('SUMMARY:Gran apertura de MU Dynasty · Reforge');
    expect(lines).toContain('URL:https://mu.example');
    expect(lines).toContain('UID:gran-apertura@mu-dynasty');
    expect(lines.at(-2)).toBe('END:VCALENDAR');
  });
});
