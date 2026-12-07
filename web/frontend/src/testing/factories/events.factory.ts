import type { EventSchedule, GameEvent, NextEvent } from '../../app/data-access/models';
import { factory } from './factory';

export const buildGameEvent = factory<GameEvent>(() => ({
  id: 'golden-invasion',
  name: 'Invasión Golden',
  kind: 'invasion',
  description: 'Monstruos dorados aparecen en los mapas principales.',
  nextStartsAt: '2027-01-20T03:30:00Z',
  durationMinutes: 30,
  timesOfDay: ['00:30', '04:30', '08:30', '12:30', '16:30', '20:30'],
}));

export const buildEventSchedule = factory<EventSchedule>(() => ({
  serverTime: '2027-01-20T02:14:05Z',
  timeZone: 'America/Argentina/Buenos_Aires',
  events: [buildGameEvent()],
}));

export const buildNextEvent = factory<NextEvent>(() => ({
  serverTime: '2027-01-20T02:14:05Z',
  event: buildGameEvent(),
}));
