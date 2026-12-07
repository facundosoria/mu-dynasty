import { toCountdownParts } from './countdown';

const ZERO = { days: 0, hours: 0, minutes: 0, seconds: 0 };

describe('toCountdownParts', () => {
  it('splits a duration into days, hours, minutes and seconds', () => {
    const ms = ((2 * 24 + 3) * 3600 + 4 * 60 + 5) * 1000;

    expect(toCountdownParts(ms)).toEqual({ days: 2, hours: 3, minutes: 4, seconds: 5 });
  });

  it('drops the fraction of a second', () => {
    expect(toCountdownParts(1999)).toEqual({ ...ZERO, seconds: 1 });
  });

  it('carries over at the limit of each unit', () => {
    expect(toCountdownParts(86_400_000)).toEqual({ ...ZERO, days: 1 });
    expect(toCountdownParts(86_399_000)).toEqual({
      days: 0,
      hours: 23,
      minutes: 59,
      seconds: 59,
    });
  });

  it.each([0, -1, -86_400_000, Number.NaN, Number.POSITIVE_INFINITY])(
    'gives zeros for %s',
    (ms) => {
      expect(toCountdownParts(ms)).toEqual(ZERO);
    },
  );
});
