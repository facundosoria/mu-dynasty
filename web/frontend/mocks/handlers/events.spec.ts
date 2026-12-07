import { getResponse } from 'msw';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { EventSchedule, NextEvent, ServerInfo } from '../../src/app/data-access/models';
import type { ScenarioName } from '../scenario';
import { eventHandlers } from './events';
import { infoHandlers } from './info';

async function ask<T>(path: string, scenario: ScenarioName = 'live'): Promise<T> {
  const request = new Request(`http://mock/api${path}`, {
    headers: { cookie: `mu_scenario=${scenario}` },
  });
  const response = await getResponse([...eventHandlers, ...infoHandlers], request);
  if (!response) throw new Error(`Nothing answers ${path}`);
  return (await response.json()) as T;
}

describe('event handlers', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2027-01-20T02:14:05Z'));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('lists the six events, the closest first, from the time of the request', async () => {
    const { events, serverTime } = await ask<EventSchedule>('/events');

    expect(serverTime).toBe('2027-01-20T02:14:05.000Z');
    // 23:14 in Argentina: Devil Square starts at 00:00.
    expect(events.map((event) => [event.id, event.nextStartsAt])).toEqual([
      ['devil-square', '2027-01-20T03:00:00.000Z'],
      ['golden-invasion', '2027-01-20T03:30:00.000Z'],
      ['blood-castle', '2027-01-20T04:00:00.000Z'],
      ['red-dragon-invasion', '2027-01-20T04:30:00.000Z'],
      ['chaos-castle', '2027-01-20T05:00:00.000Z'],
      ['white-wizard-invasion', '2027-01-20T05:30:00.000Z'],
    ]);
    expect(events[2]?.timesOfDay).toEqual(['01:00', '05:00', '09:00', '13:00', '17:00', '21:00']);
  });

  it('answers the same calendar before the opening', async () => {
    expect((await ask<EventSchedule>('/events', 'pre-launch')).events).toHaveLength(6);
  });

  it('gives the closest event', async () => {
    expect((await ask<NextEvent>('/events/next')).event?.id).toBe('devil-square');
  });

  it('has nothing scheduled in the empty scenario', async () => {
    expect((await ask<EventSchedule>('/events', 'empty')).events).toEqual([]);
    expect((await ask<NextEvent>('/events/next', 'empty')).event).toBeNull();
  });

  it('serves the decided rates and says which ones are still to be confirmed', async () => {
    const info = await ask<ServerInfo>('/server/info');
    const values = Object.fromEntries(info.rates.map((rate) => [rate.label, rate.value]));

    expect(values).toMatchObject({
      Experiencia: '500%',
      'Experiencia master': '20%',
      Drop: '70%',
      Zen: 'A confirmar',
      'Puntos por nivel': 'A confirmar',
    });
    expect(info.classes).toHaveLength(7);
    expect(info.commands.filter((c) => c.cost !== null).map((c) => c.command)).toEqual([
      '/post',
      '/pkclear',
    ]);
  });
});
