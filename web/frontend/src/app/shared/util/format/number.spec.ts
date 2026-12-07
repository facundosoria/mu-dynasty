import { formatBytes, formatNumber } from './number';

describe('formatNumber', () => {
  it('groups thousands and uses a decimal comma', () => {
    expect(formatNumber(1_234_567.5)).toBe('1.234.567,5');
  });

  it('keeps the sign of a negative number', () => {
    expect(formatNumber(-12)).toBe('-12');
  });

  it('accepts another locale', () => {
    expect(formatNumber(1.5, 'en-US')).toBe('1.5');
  });
});

describe('formatBytes', () => {
  it.each([
    [0, '0 B'],
    [-5, '0 B'],
    [1023, '1023 B'],
    [1024, '1 KB'],
    [1_048_575, '1 MB'],
    [1.8 * 1024 ** 3, '1,8 GB'],
    [2 * 1024 ** 4, '2 TB'],
  ])('writes %i bytes as «%s»', (bytes, expected) => {
    expect(formatBytes(bytes).replace('.', '')).toBe(expected);
  });

  it('stops at the largest unit', () => {
    expect(formatBytes(4096 * 1024 ** 4).replace('.', '')).toBe('4096 TB');
  });
});
