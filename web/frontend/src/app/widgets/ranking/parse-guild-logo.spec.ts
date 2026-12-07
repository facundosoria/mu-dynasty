import { parseGuildLogo } from './parse-guild-logo';

const LOGO = '0123456789abcdef'.repeat(4);

describe('parseGuildLogo', () => {
  it('reads sixty four hexadecimal digits as palette indices', () => {
    const indices = parseGuildLogo(LOGO);

    expect(indices).toHaveLength(64);
    expect(indices?.slice(0, 16)).toEqual([0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15]);
  });

  it.each([
    ['an empty text', ''],
    ['one digit less', LOGO.slice(1)],
    ['one digit more', `${LOGO}1`],
    ['capital letters', LOGO.toUpperCase()],
    ['a letter out of the base', `g${LOGO.slice(1)}`],
  ])('answers null for %s', (_, logo) => {
    expect(parseGuildLogo(logo)).toBeNull();
  });
});
