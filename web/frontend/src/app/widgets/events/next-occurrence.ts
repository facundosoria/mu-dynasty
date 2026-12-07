// No imports on purpose: the mock server uses this file too.

const SECOND_MS = 1000;
const MINUTE_MS = 60 * SECOND_MS;
const HOUR_MS = 60 * MINUTE_MS;
const DAY_MS = 24 * HOUR_MS;
const TIME_OF_DAY = /^([01]\d|2[0-3]):([0-5]\d)$/;

const formatters = new Map<string, Intl.DateTimeFormat>();

function formatterFor(timeZone: string): Intl.DateTimeFormat {
  let formatter = formatters.get(timeZone);
  if (!formatter) {
    formatter = new Intl.DateTimeFormat('en-US', {
      timeZone,
      hourCycle: 'h23',
      year: 'numeric',
      month: 'numeric',
      day: 'numeric',
      hour: 'numeric',
      minute: 'numeric',
      second: 'numeric',
    });
    formatters.set(timeZone, formatter);
  }
  return formatter;
}

/** How far the wall clock of the zone is from UTC at an instant. */
function offsetAt(timeZone: string, utcMs: number): number {
  const parts = formatterFor(timeZone).formatToParts(utcMs);
  const part = (type: Intl.DateTimeFormatPartTypes): number =>
    Number(parts.find((found) => found.type === type)?.value);
  const wall = Date.UTC(
    part('year'),
    part('month') - 1,
    part('day'),
    part('hour'),
    part('minute'),
    part('second'),
  );
  return wall - Math.floor(utcMs / SECOND_MS) * SECOND_MS;
}

/** The instant of a wall clock time, which is given as if it were UTC. */
function instantOf(wallMs: number, timeZone: string): number {
  // The offsets on both sides of any clock change that could touch this time.
  const before = offsetAt(timeZone, wallMs - DAY_MS);
  const after = offsetAt(timeZone, wallMs + DAY_MS);
  const matches = [wallMs - before, wallMs - after].filter(
    (utc) => utc + offsetAt(timeZone, utc) === wallMs,
  );
  // A repeated hour counts the first time; a skipped one moves on with the clock.
  return matches.length > 0 ? Math.min(...matches) : wallMs - before;
}

/** The next instant, from `nowMs` on, at which the clocks of an IANA zone show `HH:mm`. */
export function nextOccurrence(timeOfDay: string, timeZone: string, nowMs: number): number {
  const match = TIME_OF_DAY.exec(timeOfDay);
  if (!match) throw new RangeError(`Not a time of day: ${timeOfDay}`);
  const sinceMidnight = Number(match[1]) * HOUR_MS + Number(match[2]) * MINUTE_MS;
  const today = Math.floor((nowMs + offsetAt(timeZone, nowMs)) / DAY_MS) * DAY_MS;
  // Starts yesterday: a time skipped by a clock change can fall after midnight.
  let wall = today - DAY_MS + sinceMidnight;
  let instant = instantOf(wall, timeZone);
  while (instant < nowMs) {
    wall += DAY_MS;
    instant = instantOf(wall, timeZone);
  }
  return instant;
}
