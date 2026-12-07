import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import {
  COMPONENTS,
  REQUIRED,
  composite,
  contrastRatio,
  keyOf,
  luminance,
  measure,
  paletteOf,
  parseColor,
  problems,
  table,
} from './check-contrast';

const black = parseColor('#000000');
const white = parseColor('#ffffff');

describe('parseColor', () => {
  it.each([
    ['#0b0912', { r: 11, g: 9, b: 18, a: 1 }],
    ['rgb(23 17 36 / 0.75)', { r: 23, g: 17, b: 36, a: 0.75 }],
    ['rgb(1 2 3)', { r: 1, g: 2, b: 3, a: 1 }],
  ])('reads %s', (value, expected) => {
    expect(parseColor(value)).toEqual(expected);
  });

  it('refuses what it cannot read', () => {
    expect(() => parseColor('rebeccapurple')).toThrow('rebeccapurple');
  });
});

describe('contrast', () => {
  it('matches the known values of WCAG', () => {
    expect(luminance(black)).toBe(0);
    expect(luminance(white)).toBeCloseTo(1, 10);
    expect(contrastRatio(black, white)).toBeCloseTo(21, 10);
    expect(contrastRatio(white, black)).toBeCloseTo(21, 10);
    expect(contrastRatio(white, white)).toBe(1);
    // The lightest grey that reaches 4.5 on white, and the primary red.
    expect(contrastRatio(parseColor('#767676'), white)).toBeCloseTo(4.54, 2);
    expect(contrastRatio(parseColor('#ff0000'), white)).toBeCloseTo(4, 2);
    // A dark channel, below the knee of the curve.
    expect(luminance(parseColor('#0a0a0a'))).toBeCloseTo(0.003035, 6);
  });

  it('lays a translucent colour over its background', () => {
    expect(composite({ ...white, a: 0.5 }, black)).toEqual({ r: 127.5, g: 127.5, b: 127.5, a: 1 });
  });
});

describe('measure', () => {
  const palette = paletteOf({
    color: {
      white: { $value: '#ffffff' },
      page: { $value: '#000000' },
      ink: { $value: '{color.white}' },
      veil: { $value: 'rgb(255 255 255 / 0.5)' },
    },
  });

  it('follows references and composes the layers', () => {
    const solid = measure(palette, { text: 'ink', background: ['page'], minimum: 4.5 });
    const veiled = measure(palette, { text: 'ink', background: ['page', 'veil'], minimum: 4.5 });

    expect(solid.ratio).toBeCloseTo(21, 10);
    expect(veiled.ratio).toBeLessThan(solid.ratio);
  });

  it('accepts a literal colour', () => {
    const pair = { text: '#000000', background: ['white'], minimum: 4.5 };

    expect(measure(palette, pair).ratio).toBeCloseTo(21, 10);
  });

  it.each([
    [{ text: 'missing', background: ['page'], minimum: 3 }, 'missing'],
    [{ text: 'ink', background: [], minimum: 3 }, 'no background'],
  ])('refuses %o', (pair, message) => {
    expect(() => measure(palette, pair)).toThrow(message);
  });
});

describe('problems', () => {
  const measured = (ratio: number) => ({
    text: 'a',
    background: ['b', 'c'],
    minimum: 3,
    ratio,
  });
  it.each([
    ['a pair that passes', 4, []],
    ['a pair at its minimum', 3, []],
    ['a pair that fails', 2, ['a on b + c is 2.00:1, below 3:1.']],
  ])('judges %s', (_case, ratio, expected) => {
    expect(problems([measured(ratio)])).toEqual(expected);
  });

  it('marks the failures in the table', () => {
    const text = table([measured(4), measured(2)]);

    expect(text).toContain('| `a` | `b` + `c` | 4.00:1 | 3:1 | Pasa |');
    expect(text).toContain('**No llega**');
  });
});

describe('the pairs of the design system', () => {
  const file = resolve(import.meta.dirname, '../tokens/color.tokens.json');
  const palette = paletteOf(JSON.parse(readFileSync(file, 'utf8')) as Record<string, unknown>);
  const measures = [...REQUIRED, ...COMPONENTS].map((pair) => measure(palette, pair));

  it('all reach their minimum', () => {
    expect(problems(measures)).toEqual([]);
  });

  it('measure the border of a control on every surface it sits on', () => {
    const control = measures.filter(({ text }) => text === 'border.control');

    expect(control.map(keyOf)).toEqual([
      'border.control on bg.page',
      'border.control on bg.section',
      'border.control on bg.page + bg.surface',
      'border.control on bg.page + bg.surface-quiet',
      'border.control on bg.section + bg.surface-quiet',
      'border.control on bg.page + bg.surface + bg.surface-quiet',
    ]);
    for (const { minimum } of control) expect(minimum).toBe(3);
  });

  it('are written down in docs/design-system.md', () => {
    const doc = readFileSync(resolve(import.meta.dirname, '../../docs/design-system.md'), 'utf8');

    expect(doc.split(String.fromCharCode(13)).join('')).toContain(table(measures));
  });
});
