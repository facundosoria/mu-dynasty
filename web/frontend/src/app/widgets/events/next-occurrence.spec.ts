import { formatTime } from '@shared/util';
import { nextOccurrence } from './next-occurrence';

const ARGENTINA = 'America/Argentina/Buenos_Aires';
const MADRID = 'Europe/Madrid';

const next = (time: string, zone: string, from: string): string =>
  new Date(nextOccurrence(time, zone, Date.parse(from))).toISOString();

describe('nextOccurrence', () => {
  it('finds the time later the same day in the zone', () => {
    expect(next('21:00', ARGENTINA, '2027-01-20T12:00:00Z')).toBe('2027-01-21T00:00:00.000Z');
  });

  it('goes to the next day once the time is past', () => {
    expect(next('01:00', ARGENTINA, '2027-01-20T04:00:01Z')).toBe('2027-01-21T04:00:00.000Z');
  });

  it('takes the day of the zone, not that of UTC', () => {
    // 22:30 of the 19th in Argentina.
    expect(next('23:00', ARGENTINA, '2027-01-20T01:30:00Z')).toBe('2027-01-20T02:00:00.000Z');
  });

  it('counts the instant it is asked at', () => {
    expect(next('01:00', ARGENTINA, '2027-01-20T04:00:00Z')).toBe('2027-01-20T04:00:00.000Z');
  });

  it.each([
    ['in winter', '2027-03-27T12:00:00Z', '2027-03-28T00:00:00.000Z'],
    ['in summer', '2027-03-28T12:00:00Z', '2027-03-28T23:00:00.000Z'],
  ])('follows the offset of the zone %s', (_season, from, instant) => {
    expect(next('01:00', MADRID, from)).toBe(instant);
  });

  it('moves a time the clock skips to after the jump', () => {
    // 02:30 does not happen in Madrid on the 28th of March 2027.
    const instant = next('02:30', MADRID, '2027-03-28T00:00:00Z');

    expect(instant).toBe('2027-03-28T01:30:00.000Z');
    expect(formatTime(instant, MADRID)).toBe('03:30');
  });

  it('takes the first of a time the clock repeats', () => {
    expect(next('02:30', MADRID, '2027-10-30T22:30:00Z')).toBe('2027-10-31T00:30:00.000Z');
  });

  it('reads differently for the player once summer time starts there', () => {
    const local = (from: string) => formatTime(next('21:00', ARGENTINA, from), MADRID);

    expect(local('2027-03-26T12:00:00Z')).toBe('01:00');
    expect(local('2027-03-29T12:00:00Z')).toBe('02:00');
  });

  it.each(['24:00', '9:00', 'x'])('rejects %s', (time) => {
    expect(() => nextOccurrence(time, ARGENTINA, 0)).toThrow(RangeError);
  });
});
