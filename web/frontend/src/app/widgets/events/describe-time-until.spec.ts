import { describeTimeUntil } from './describe-time-until';
import { nextOccurrence } from './next-occurrence';

const SECOND = 1000;
const MINUTE = 60 * SECOND;
const HOUR = 60 * MINUTE;

describe('describeTimeUntil', () => {
  it.each([
    [0, 'Ahora'],
    [-HOUR, 'Ahora'],
    [999, 'Ahora'],
    [45 * SECOND, 'en 45 s'],
    [MINUTE, 'en 1 min'],
    [12 * MINUTE + 30 * SECOND, 'en 12 min'],
    [59 * MINUTE + 59 * SECOND, 'en 59 min'],
    [3 * HOUR + 5 * MINUTE, 'en 3 h 05 min'],
    [26 * HOUR, 'en 26 h 00 min'],
  ])('describes %i ms ahead as «%s»', (ahead, text) => {
    const now = Date.parse('2027-01-20T12:00:00Z');

    expect(describeTimeUntil(now + ahead, now)).toBe(text);
  });

  it('counts across midnight', () => {
    const now = Date.parse('2027-01-20T23:50:00-03:00');
    const start = nextOccurrence('00:20', 'America/Argentina/Buenos_Aires', now);

    expect(describeTimeUntil(start, now)).toBe('en 30 min');
  });

  it('counts real time when the clock of the player jumps to summer time', () => {
    // Midnight in Madrid; the clock goes from 02:00 to 03:00 that night.
    const now = Date.parse('2027-03-28T00:00:00+01:00');
    const start = nextOccurrence('04:00', 'Europe/Madrid', now);

    expect(describeTimeUntil(start, now)).toBe('en 3 h 00 min');
  });
});
