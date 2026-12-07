import { render, screen } from '@testing-library/angular';
import { buildGameEvent } from '../../../testing/factories';
import { EventCountdown } from './event-countdown';
import { eventStatus } from './event-status';

const START = Date.parse('2027-01-20T03:30:00Z');
const MINUTE = 60_000;

const event = buildGameEvent({ nextStartsAt: new Date(START).toISOString(), durationMinutes: 30 });

async function show(inputs: Record<string, unknown>) {
  const view = await render(EventCountdown, { inputs: { event, now: START, ...inputs } });
  const text = () => view.container.textContent.replace(/\s+/g, ' ').trim();
  const at = async (now: number) => {
    await view.rerender({ inputs: { now }, partialUpdate: true });
    await view.fixture.whenStable();
    return text();
  };
  return { ...view, text, at };
}

describe('EventCountdown', () => {
  it('names the event and says how long is left', async () => {
    const { text } = await show({ now: START - 12 * MINUTE });

    expect(text()).toBe('Invasión Golden en 12 min');
    expect(screen.queryByRole('timer')).toBeNull();
  });

  it('says that an event without a start has no time', async () => {
    const { text } = await show({ event: buildGameEvent({ nextStartsAt: null }) });

    expect(text()).toBe('Invasión Golden Sin horario');
  });

  it('says that it is under way while it lasts', async () => {
    const { text } = await show({ now: START + 29 * MINUTE });

    expect(text()).toBe('Invasión Golden En curso');
  });

  it('advances with the time it is given, without timers of its own', async () => {
    const timer = vi.spyOn(globalThis, 'setInterval');
    const { at } = await show({ now: START - 2 * MINUTE });

    expect(await at(START - MINUTE)).toBe('Invasión Golden en 1 min');
    expect(await at(START - 1000)).toBe('Invasión Golden en 1 s');
    expect(await at(START)).toBe('Invasión Golden En curso');
    expect(await at(START + 30 * MINUTE)).toBe('Invasión Golden Ahora');
    // jsdom paints frames with a fast interval of its own: only slow ones would tick a time.
    expect(timer.mock.calls.filter(([, every]) => Number(every) >= 100)).toEqual([]);
  });

  it('adds the description and a countdown as a card', async () => {
    const { text } = await show({ variant: 'card', now: START - 65 * MINUTE });

    expect(text()).toContain('en 1 h 05 min');
    expect(text()).toContain('Monstruos dorados');
    expect(screen.getByRole('timer', { name: 'Falta para Invasión Golden' })).toBeTruthy();
  });

  it('drops the countdown of a card once the event started', async () => {
    await show({ variant: 'card', now: START });

    expect(screen.queryByRole('timer')).toBeNull();
  });
});

describe('eventStatus', () => {
  it('is over at once for a started event of unknown length', () => {
    expect(eventStatus({ nextStartsAt: event.nextStartsAt, durationMinutes: null }, START)).toBe(
      'over',
    );
  });
});
