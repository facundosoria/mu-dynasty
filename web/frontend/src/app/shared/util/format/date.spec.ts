import { formatDate, formatRelative, formatTime } from './date';

const MIDNIGHT_UTC = '2027-01-01T00:00:00Z';

describe('formatDate', () => {
  it.each([
    ['short', '16/01/2027'],
    ['long', '16 de enero de 2027'],
    ['day-month', '16 de enero'],
  ] as const)('writes the %s style in Spanish', (style, expected) => {
    expect(formatDate('2027-01-16T15:00:00Z', style)).toBe(expected);
  });

  it('uses the zone of Argentina when none is given, so the year can differ from UTC', () => {
    expect(formatDate(MIDNIGHT_UTC, 'long')).toBe('31 de diciembre de 2026');
    expect(formatDate(MIDNIGHT_UTC, 'long', 'UTC')).toBe('1 de enero de 2027');
  });

  it('accepts another locale', () => {
    expect(formatDate(MIDNIGHT_UTC, 'long', 'UTC', 'en-US')).toBe('January 1, 2027');
  });
});

describe('formatTime', () => {
  it('writes midnight as 00:00', () => {
    expect(formatTime(MIDNIGHT_UTC, 'UTC')).toBe('00:00');
  });

  it('converts to the zone of the reader', () => {
    expect(formatTime(MIDNIGHT_UTC)).toBe('21:00');
    expect(formatTime(MIDNIGHT_UTC, 'Europe/Madrid')).toBe('01:00');
  });
});

describe('formatRelative', () => {
  const now = Date.parse('2027-01-16T12:00:00Z');
  const ago = (ms: number): string => new Date(now - ms).toISOString();

  it.each([
    [0, 'ahora'],
    [59_000, 'ahora'],
    [3 * 60_000, 'hace 3 min'],
    [2 * 3_600_000, 'hace 2 h'],
    [3 * 86_400_000, 'hace 3 días'],
    [65 * 86_400_000, 'hace 2 meses'],
    [800 * 86_400_000, 'hace 2 años'],
  ])('describes %i ms ago as «%s»', (ms, expected) => {
    expect(formatRelative(ago(ms), now)).toBe(expected);
  });

  it('describes an instant ahead of now', () => {
    expect(formatRelative(ago(-5 * 60_000), now)).toBe('dentro de 5 min');
  });
});
