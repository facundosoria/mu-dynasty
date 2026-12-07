/** What the equivalence does not state by itself: the shape of the rows in readable cases. */
import { describe, expect, it } from 'vitest';
import { computeStats, dealsDamage, measureAt, progression } from './item-stats';
import * as domain from './index';
import { DATA, itemById } from './real-data.testing';
import { BASE_CONFIG } from './simulation';

const { tables } = DATA;

describe('computeStats', () => {
  it('describes a weapon', () => {
    const rows = computeStats(tables, itemById('0-0'), { ...BASE_CONFIG, level: 15 });

    expect(rows.slice(0, 4)).toEqual([
      { key: 'minDamage', value: 72, delta: 66, accent: true, highlight: false, suffix: null },
      { key: 'maxDamage', value: 77, delta: 66, accent: true, highlight: false, suffix: null },
      { key: 'weaponRise', value: 20, delta: 12, accent: true, highlight: true, suffix: '%' },
      { key: 'attackSpeed', value: 50, delta: null, accent: false, highlight: false, suffix: null },
    ]);
  });

  it('shows an orb by its requirements only', () => {
    const rows = computeStats(tables, itemById('12-7'), { ...BASE_CONFIG, level: 9 });

    expect(rows.map((row) => [row.key, row.value, row.delta])).toEqual([
      ['requiredLevel', 80, null],
    ]);
  });

  it('knows what is shown by its damage', () => {
    expect(dealsDamage(itemById('0-0'))).toBe(true);
    expect(dealsDamage(itemById('8-1'))).toBe(false);
    const book = DATA.items.find((item) => item.name === 'Book of Neil');
    expect(book && dealsDamage(book)).toBe(false);
  });

  it('follows the rise in the chart of a weapon without damage', () => {
    const book = itemById(DATA.items.find((item) => item.name === 'Book of Neil')?.id ?? '');

    const series = progression(tables, book, BASE_CONFIG);

    expect(series[0]).toBeGreaterThan(0);
    expect(series[15]).toBeGreaterThan(series[0] ?? 0);
    expect(measureAt(tables, book, 0, BASE_CONFIG)?.kind).toBe('rise');
  });

  it('has nothing to chart for a ring', () => {
    expect(measureAt(tables, itemById('13-8'), 15, BASE_CONFIG)).toBeNull();
    expect(progression(tables, itemById('13-8'), BASE_CONFIG)).toEqual([]);
  });

  // Great Lord Scepter at +0: base 33.5; the excellent part is trunc(trunc(66 × 0.25) / 2) = 8
  // and the ancient part trunc((2 + trunc(170 / 60)) / 2) = 2.
  it('adds the ancient part to the scepter rise', () => {
    const rise = (excellent: boolean, ancient: boolean) =>
      computeStats(tables, itemById('2-12'), { ...BASE_CONFIG, excellent, ancient }).find(
        (row) => row.key === 'scepterRise',
      );

    expect(rise(false, false)).toMatchObject({ value: 33.5, delta: 0 });
    expect(rise(true, false)).toMatchObject({ value: 41.5, delta: 8 });
    expect(rise(true, true)).toMatchObject({ value: 43.5, delta: 10 });
  });
});

describe('the public API of the domain', () => {
  it('has no module state to initialise', () => {
    expect(Object.keys(domain)).not.toContain('initTables');
    expect(domain.computeStats).toBe(computeStats);
  });
});
