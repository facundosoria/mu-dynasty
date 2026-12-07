import { nextOccurrence } from '../../src/app/widgets/events/next-occurrence';
import type { EventSchedule, GameEvent, NextEvent } from '../../src/app/data-access/models';
import { buildEventSchedule, buildGameEvent, buildNextEvent } from '../../src/testing/factories';
import type { ScenarioName } from '../scenario';

const TIME_ZONE = 'America/Argentina/Buenos_Aires';
const HOURS_PER_DAY = 24;
/** The default cadence of OpenMU for mini games and invasions. */
const EVERY_HOURS = 4;

type Definition = Pick<GameEvent, 'id' | 'name' | 'kind' | 'description'> & {
  readonly firstAt: string;
  readonly minutes: number;
};

const DEFINITIONS: readonly Definition[] = [
  {
    id: 'blood-castle',
    name: 'Blood Castle',
    kind: 'mini-game',
    description: 'Entrá con tu Cloak of Invisibility y rescatá el arma del arcángel.',
    firstAt: '01:00',
    minutes: 20,
  },
  {
    id: 'devil-square',
    name: 'Devil Square',
    kind: 'mini-game',
    description: 'Aguantá las oleadas de monstruos en la plaza del diablo.',
    firstAt: '00:00',
    minutes: 25,
  },
  {
    id: 'chaos-castle',
    name: 'Chaos Castle',
    kind: 'mini-game',
    description: 'Todos contra todos: gana quien queda en pie.',
    firstAt: '02:00',
    minutes: 15,
  },
  {
    id: 'golden-invasion',
    name: 'Invasión Golden',
    kind: 'invasion',
    description: 'Monstruos dorados aparecen en los mapas principales.',
    firstAt: '00:30',
    minutes: 30,
  },
  {
    id: 'red-dragon-invasion',
    name: 'Invasión Red Dragon',
    kind: 'invasion',
    description: 'Los dragones rojos atacan los mapas principales.',
    firstAt: '01:30',
    minutes: 30,
  },
  {
    id: 'white-wizard-invasion',
    name: 'Invasión White Wizard',
    kind: 'invasion',
    description: 'El mago blanco aparece con su séquito.',
    firstAt: '02:30',
    minutes: 30,
  },
];

/** `HH:mm` every few hours through the day, from the first one. */
function timesFrom(firstAt: string): string[] {
  const [hour = '00', minute = '00'] = firstAt.split(':');
  return Array.from({ length: HOURS_PER_DAY / EVERY_HOURS }, (_, turn) => {
    const next = (Number(hour) + turn * EVERY_HOURS) % HOURS_PER_DAY;
    return `${String(next).padStart(2, '0')}:${minute}`;
  });
}

function startsAt(timesOfDay: readonly string[], now: number): string {
  const first = Math.min(...timesOfDay.map((time) => nextOccurrence(time, TIME_ZONE, now)));
  return new Date(first).toISOString();
}

/** The events of the calendar, the closest first. Before the opening it is the same. */
export function eventsFor(scenario: ScenarioName, now: number): GameEvent[] {
  if (scenario === 'empty') return [];
  return DEFINITIONS.map(({ firstAt, minutes, ...event }) => {
    const timesOfDay = timesFrom(firstAt);
    return buildGameEvent({
      ...event,
      timesOfDay,
      durationMinutes: minutes,
      nextStartsAt: startsAt(timesOfDay, now),
    });
  }).sort((a, b) => String(a.nextStartsAt).localeCompare(String(b.nextStartsAt)));
}

export function eventScheduleFor(scenario: ScenarioName, now: number): EventSchedule {
  return buildEventSchedule({
    serverTime: new Date(now).toISOString(),
    timeZone: TIME_ZONE,
    events: eventsFor(scenario, now),
  });
}

export function nextEventFor(scenario: ScenarioName, now: number): NextEvent {
  return buildNextEvent({
    serverTime: new Date(now).toISOString(),
    event: eventsFor(scenario, now)[0] ?? null,
  });
}
