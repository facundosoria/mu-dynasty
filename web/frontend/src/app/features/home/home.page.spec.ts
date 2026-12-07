import { LiveAnnouncer } from '@angular/cdk/a11y';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DeferBlockBehavior, TestBed } from '@angular/core/testing';
import { MotionService } from '@shared/motion';
import { render, screen, within } from '@testing-library/angular';
import { vi } from 'vitest';
import { buildServerFacts, buildServerStatus } from '../../../testing/factories';
import { entrancePlayed } from './home-entrance.state';
import { HomePage } from './home.page';
import { type World, homeWorld } from './home.testing';

async function show(world: World = {}, answer: 'facts' | 'error' | 'none' = 'facts') {
  const fakes = homeWorld(world);
  const announce = vi.fn(() => Promise.resolve());
  const view = await render(HomePage, {
    providers: [
      ...fakes.providers,
      { provide: LiveAnnouncer, useValue: { announce } },
      provideHttpClient(),
      provideHttpClientTesting(),
    ],
    // The blocks below the hero stay as their rooms: each one has its own tests.
    deferBlockBehavior: DeferBlockBehavior.Manual,
    detectChangesOnRender: false,
  });
  const transition = vi.spyOn(TestBed.inject(MotionService), 'transition');
  view.fixture.detectChanges();
  if (answer !== 'none') {
    const request = TestBed.inject(HttpTestingController).expectOne('/api/server/facts');
    if (answer === 'facts') request.flush(buildServerFacts());
    else request.flush(null, { status: 500, statusText: 'Error' });
    await view.fixture.whenStable();
    view.fixture.detectChanges();
  }
  return { ...fakes, ...view, announce, transition };
}

/** Room for the first load of a chunk while the whole suite runs. */
const FETCH = { timeout: 4000 };

const rooms = (container: Element): string[] =>
  Array.from(container.querySelectorAll('[class^="home__"]'), (room) => room.className).filter(
    (name) => !/special|community/.test(name),
  );

const facts = (): HTMLElement | null =>
  screen.queryByRole('group', { name: 'Datos clave del servidor' });

describe('HomePage', () => {
  beforeEach(() => {
    entrancePlayed.set(false);
  });

  it('shows the facts of the server', async () => {
    await show();

    const strip = facts();
    expect(strip && within(strip).getByText('Season 6 Ep. 3')).toBeTruthy();
    expect(strip?.querySelectorAll('mu-stat')).toHaveLength(5);
    expect(strip && within(strip).queryByText('En línea')).toBeNull();
  });

  it('adds the players online once the site is live', async () => {
    await show({ phase: 'live' });

    const strip = facts();
    expect(strip?.querySelectorAll('mu-stat')).toHaveLength(6);
    expect(strip && within(strip).getByText('En línea')).toBeTruthy();
    expect(strip && within(strip).getByText('184')).toBeTruthy();
  });

  it('counts no players while the live server is down', async () => {
    await show({
      phase: 'live',
      server: buildServerStatus({ state: 'offline', playersOnline: 0 }),
    });

    expect(facts()?.querySelectorAll('mu-stat')).toHaveLength(5);
  });

  it('keeps the shape of the strip while the facts are on their way', async () => {
    const { container } = await show({}, 'none');

    expect(container.querySelector('mu-server-facts-skeleton')).toBeTruthy();
  });

  it('leaves the strip out when the facts cannot be asked, and keeps the rest', async () => {
    const { container } = await show({}, 'error');

    expect(facts()).toBeNull();
    expect(container.querySelector('mu-server-facts-skeleton')).toBeNull();
    expect(screen.queryByRole('alert')).toBeNull();
    expect(screen.getByRole('heading', { level: 1 })).toBeTruthy();
  });

  it('makes the entrance of the hero the first time', async () => {
    const { container } = await show();

    expect(container.querySelector('mu-hero .mu-enter-rise')).toBeTruthy();
    expect(entrancePlayed()).toBe(true);
  });

  it('draws the blocks of the phase, in order', async () => {
    const { container } = await show();

    expect(rooms(container)).toEqual(['home__news-room', 'home__faq-room']);
  });

  it('draws the blocks of the live server', async () => {
    const { container } = await show({ phase: 'live' });

    expect(rooms(container)).toEqual([
      'home__news-room',
      'home__ranking-room',
      'home__next-event-room',
    ]);
  });

  it('changes the blocks in a view transition and tells it once when the site opens', async () => {
    const { container, fixture, launch, transition, announce } = await show();
    const set = async (phase: 'pre-launch' | 'live'): Promise<void> => {
      launch.phase.set(phase);
      await fixture.whenStable();
      fixture.detectChanges();
    };

    await set('live');
    await set('live');

    expect(rooms(container)).toContain('home__ranking-room');
    expect(rooms(container)).not.toContain('home__faq-room');
    expect(transition).toHaveBeenCalledOnce();
    // The announcer is fetched when there is something to say.
    await vi.waitFor(() => {
      expect(announce).toHaveBeenCalledExactlyOnceWith('El servidor ya está abierto');
    }, FETCH);
  });

  it('tells nothing of a site that was already open', async () => {
    const { transition, announce } = await show({ phase: 'live' });

    expect(transition).not.toHaveBeenCalled();
    expect(announce).not.toHaveBeenCalled();
  });

  it('takes the first answer of the launch as news to nobody', async () => {
    const { fixture, launch, announce } = await show({ opensAt: null });

    launch.opensAt.set('2027-01-16T00:00:00Z');
    launch.phase.set('live');
    await fixture.whenStable();

    expect(announce).not.toHaveBeenCalled();
  });
});
