import { Clock } from '@core';
import { signal } from '@angular/core';
import { render, screen } from '@testing-library/angular';
import { buildGameEvent } from '../../../testing/factories';
import { EventTimes } from './event-times';

const ARGENTINA = 'America/Argentina/Buenos_Aires';

async function show(player: string, now: string, timesOfDay = ['01:00', '21:00']) {
  const resolved = new Intl.DateTimeFormat().resolvedOptions();
  vi.spyOn(Intl.DateTimeFormat.prototype, 'resolvedOptions').mockReturnValue({
    ...resolved,
    timeZone: player,
  });
  const view = await render(EventTimes, {
    inputs: { event: buildGameEvent({ timesOfDay }), timeZone: ARGENTINA },
    providers: [{ provide: Clock, useValue: { now: signal(Date.parse(now)) } }],
  });
  await view.fixture.whenStable();
  view.fixture.detectChanges();
  return () =>
    screen.queryAllByRole('listitem').map((item) => item.textContent.replace(/\s+/g, ' ').trim());
}

describe('EventTimes', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows one time in the zone of the server', async () => {
    const times = await show(ARGENTINA, '2027-01-20T12:00:00Z');

    expect(times()).toEqual(['01:00', '21:00']);
  });

  it('shows one time in a zone that reads the same', async () => {
    const times = await show('America/Montevideo', '2027-01-20T12:00:00Z');

    expect(times()).toEqual(['01:00', '21:00']);
  });

  it('puts the time of the player first and the server’s in brackets', async () => {
    const times = await show('Europe/Madrid', '2027-01-20T12:00:00Z');

    expect(times()).toEqual(['05:00 (01:00)', '01:00 (21:00)']);
  });

  it('follows the summer time of the player', async () => {
    const times = await show('Europe/Madrid', '2027-07-20T12:00:00Z', ['01:00']);

    expect(times()).toEqual(['06:00 (01:00)']);
  });

  it('says that there is no time', async () => {
    await show(ARGENTINA, '2027-01-20T12:00:00Z', []);

    expect(screen.getByText('Sin horario')).toBeTruthy();
  });
});
