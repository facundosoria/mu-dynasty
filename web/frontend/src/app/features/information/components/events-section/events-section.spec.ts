import { signal } from '@angular/core';
import { Clock, ViewportService } from '@core';
import type { EventSchedule } from '@data-access/models';
import type { ViewState } from '@shared/util';
import { render, screen, within } from '@testing-library/angular';
import { buildEventSchedule, buildGameEvent } from '../../../../../testing/factories';
import { EventsSection } from './events-section';

const START = Date.parse('2027-01-20T03:30:00Z');
const schedule = buildEventSchedule({
  events: [
    buildGameEvent({ nextStartsAt: new Date(START).toISOString(), durationMinutes: 30 }),
    buildGameEvent({ id: 'happy-hour', name: 'Happy Hour', kind: 'boost', nextStartsAt: null }),
  ],
});
const ready: ViewState<EventSchedule> = { status: 'ready', value: schedule, refreshing: false };

async function show({ wide = true, now = START - 600_000, state = ready } = {}) {
  const outdated = vi.fn();
  const view = await render(EventsSection, {
    inputs: { state, now },
    on: { outdated },
    providers: [
      { provide: ViewportService, useValue: { atLeast: () => signal(wide) } },
      { provide: Clock, useValue: { now: signal(now) } },
    ],
  });
  await view.fixture.whenStable();
  const later = async (at: number) => {
    view.fixture.componentRef.setInput('now', at);
    await view.fixture.whenStable();
  };
  return { ...view, outdated, later };
}

describe('EventsSection', () => {
  it('shows the calendar as a table', async () => {
    await show();

    const table = screen.getByRole('table', { name: 'Calendario de eventos' });
    const row = within(table).getByRole('row', { name: /Invasión Golden/ });
    expect(row.textContent).toContain('Invasión');
    expect(row.textContent).toContain('en 10 min');
    const boost = within(table).getByRole('row', { name: /Happy Hour/ });
    expect(boost.textContent).toContain('Bonus');
    expect(boost.textContent).toContain('Sin horario');
  });

  it('shows it as a list in a narrow window', async () => {
    await show({ wide: false });

    expect(screen.queryByRole('table')).toBeNull();
    expect(screen.getByRole('heading', { level: 3, name: 'Happy Hour' })).toBeTruthy();
  });

  it('asks for the calendar again once, when an event ends', async () => {
    const { outdated, later } = await show();

    await later(START + 60_000);
    expect(outdated).not.toHaveBeenCalled();

    await later(START + 1_800_000);
    await later(START + 1_801_000);

    expect(outdated).toHaveBeenCalledTimes(1);
  });

  it('says when there is nothing scheduled', async () => {
    await show({ state: { status: 'empty' } });

    expect(screen.getByText('No hay eventos programados por ahora')).toBeTruthy();
  });

  it('keeps four rows while it loads', async () => {
    const { container } = await show({ state: { status: 'loading' } });

    expect(container.querySelectorAll('mu-skeleton')).toHaveLength(4);
  });
});
