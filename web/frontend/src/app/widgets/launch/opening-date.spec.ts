import { dayAndTime, isSameDay, openingDate } from './opening-date';

const ARGENTINA = 'America/Argentina/Buenos_Aires';

describe('opening date', () => {
  it('splits the date in the zone of the server', () => {
    expect(openingDate('2027-01-16T00:00:00Z', ARGENTINA)).toEqual({
      day: '15',
      monthYear: 'enero 2027',
    });
  });

  it('keeps two digits for the first days of a month', () => {
    expect(openingDate('2027-03-05T15:00:00Z', ARGENTINA)).toEqual({
      day: '05',
      monthYear: 'marzo 2027',
    });
  });

  it('writes the day and the time of the server', () => {
    expect(dayAndTime('2027-01-16T00:00:00Z')).toBe('15 de enero, 21:00');
  });

  it('compares days where the server is, not in universal time', () => {
    const opening = '2027-01-16T00:00:00Z';

    expect(isSameDay('2027-01-15T04:00:00Z', opening)).toBe(true);
    expect(isSameDay('2027-01-15T02:00:00Z', opening)).toBe(false);
  });
});
