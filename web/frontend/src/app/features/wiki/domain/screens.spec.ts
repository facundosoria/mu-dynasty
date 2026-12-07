/** The calculations that lived inside `app.js`, with values read from the data by hand. */
import { describe, expect, it } from 'vitest';
import { displayedDefense, round1 } from './formulas';
import { progression } from './item-stats';
import { levelTable, type LevelRow } from './level-table';
import { refinementCurve } from './refinement-curve';
import { DATA, ITEMS_BY_ID, itemById, setNamed } from './real-data.testing';
import { compareSet, setOfItem, sortSets } from './set-bonus';
import { BASE_CONFIG, LEVELS } from './simulation';

const { tables, sets, tierLabels } = DATA;
const dragon = setNamed('Dragon');

describe('compareSet', () => {
  it('is the Dragon set, number 1', () => {
    expect(dragon.number).toBe(1);
    expect(dragon.pieces).toEqual(['7-1', '8-1', '9-1', '10-1', '11-1']);
  });

  // Base defense 24 + 37 + 26 + 14 + 15 = 116; each piece adds defenseIncreaseByLevel.
  it.each([
    // level, loose, multiplier, complete
    [0, 116, 1, 116], // 116 + 5 × 0
    [9, 251, 1, 251], // 116 + 5 × 27
    [10, 271, 1.05, 284], // 116 + 5 × 31; floor(271 × 1.05 = 284.55)
    [15, 446, 1 + 6 * 0.05, 579], // 116 + 5 × 66; floor(446 × 1.30 = 579.8)
  ])('compares it at +%i', (level, loose, multiplier, complete) => {
    const comparison = compareSet(tables, dragon, ITEMS_BY_ID, level);

    expect(comparison).toMatchObject({
      level,
      looseDefense: loose,
      multiplier,
      setDefense: complete,
      bonusDefense: complete - loose,
    });
    expect(comparison.looseSeries[level]).toBe(loose);
    expect(comparison.setSeries[level]).toBe(complete);
  });

  it('lists the defense of each piece', () => {
    const { pieces } = compareSet(tables, dragon, ITEMS_BY_ID, 15);

    expect(pieces.map((piece) => [piece.item.name, piece.defense])).toEqual([
      ['Dragon Helm', 90],
      ['Dragon Armor', 103],
      ['Dragon Pants', 92],
      ['Dragon Gloves', 80],
      ['Dragon Boots', 81],
    ]);
  });

  it('gives both series from +0 to +15 and the multipliers from +10 to +15', () => {
    const comparison = compareSet(tables, dragon, ITEMS_BY_ID, 0);

    expect(comparison.looseSeries).toHaveLength(16);
    expect(comparison.setSeries).toHaveLength(16);
    expect(comparison.bonusLevels.map((entry) => entry.level)).toEqual([10, 11, 12, 13, 14, 15]);
    expect(comparison.bonusLevels[0]).toEqual({ level: 10, multiplier: 1.05, defense: 284 });
    expect(comparison.bonusLevels[5]?.defense).toBe(579);
  });

  it('leaves out a piece that the catalog does not have', () => {
    const missing = { ...dragon, pieces: ['7-1', '99-99'] };

    const comparison = compareSet(tables, missing, ITEMS_BY_ID, 0);

    expect(comparison.pieces).toHaveLength(1);
    expect(comparison.looseDefense).toBe(24);
  });

  it('finds the set of an item and sorts the sets by tier and name', () => {
    expect(setOfItem(sets, '8-1')).toBe(dragon);
    expect(setOfItem(sets, '0-0')).toBeUndefined();

    const sorted = sortSets(sets);
    expect(sorted).toHaveLength(68);
    expect(sorted).not.toBe(sets);
    for (const [index, set] of sorted.slice(1).entries()) {
      const previous = sorted[index] ?? set;
      expect(
        previous.tier - set.tier || previous.name.localeCompare(set.name, 'es'),
      ).toBeLessThanOrEqual(0);
    }
  });
});

describe('levelTable', () => {
  const excellent = { ...BASE_CONFIG, excellent: true };
  const rowsOf = (id: string, config = BASE_CONFIG): LevelRow[] =>
    levelTable(tables, itemById(id), config);

  it('lists the damage and the rise of a weapon', () => {
    const rows = rowsOf('0-0');

    expect(rows.map((row) => row.level)).toEqual(LEVELS);
    expect(rows[0]).toEqual({ kind: 'damage', level: 0, min: 6, max: 11, rise: 8 });
    expect(rows[15]).toEqual({ kind: 'damage', level: 15, min: 72, max: 77, rise: 20 });
    // Excellent +15: factor 0.75, so trunc(6 × 0.75) = 4 more damage and 8 × 0.75 = 6 more rise.
    expect(rowsOf('0-0', excellent)[15]).toMatchObject({ min: 76, max: 81, rise: 26 });
    expect(rowsOf('0-0', { ...BASE_CONFIG, option: 4 })[0]).toMatchObject({ min: 22 });
    // Ancient +0: trunc(6 × 0.25) = 1, then 5 + trunc(36 / 40) = 5.
    expect(rowsOf('0-0', { ...excellent, ancient: true })[0]).toMatchObject({ min: 12 });
  });

  it('lists the base and displayed defense of an armor', () => {
    const rows = rowsOf('8-1');

    expect(rows[0]).toEqual({
      kind: 'defense',
      level: 0,
      defense: 37,
      displayed: 18.5,
      rise: null,
    });
    expect(rows[11]).toMatchObject({ defense: 73, displayed: 36.5 });
    expect(rowsOf('8-1', { ...BASE_CONFIG, option: 4 })[0]).toMatchObject({ defense: 53 });
  });

  it('lists a shield with its own table and without excellent defense', () => {
    expect(rowsOf('6-0')[15]).toMatchObject({ defense: 16, displayed: 8, rise: null });
    expect(rowsOf('6-0', excellent)[15]).toMatchObject({ defense: 16 });
    // Ancient +0: 1 + 2 + trunc((1 + 0) × 20 / 33) = 3.
    expect(rowsOf('6-0', { ...excellent, ancient: true })[0]).toMatchObject({ defense: 3 });
  });

  it('lists the wings, the third ones with their own table', () => {
    expect(rowsOf('12-0')[15]).toMatchObject({ kind: 'defense', defense: 76, displayed: 38 });
    const third = DATA.items.find((item) => item.name === 'Wing of Storm');
    expect(rowsOf(third?.id ?? '')[15]).toMatchObject({ defense: 141, displayed: 70.5 });
  });

  it('lists only the rise of a book, the same the chart draws', () => {
    const rows = rowsOf('5-22');

    expect(rows).toHaveLength(16);
    expect(rows[0]?.kind).toBe('rise');
    expect(Object.keys(rows[0] ?? {}).sort()).toEqual(['kind', 'level', 'rise']);
    expect(rows.map((row) => row.rise)).toEqual(
      progression(tables, itemById('5-22'), BASE_CONFIG).map((rise) => round1(rise)),
    );
  });

  it.each([
    ['a ring', '13-8'],
    ['a pendant', '13-12'],
    ['a transformation ring', '13-10'],
    ['ammunition', '4-15'],
    ['an orb', '12-7'],
  ])('has neither a table nor a chart for %s', (_case, id) => {
    const ancient = { ...excellent, ancient: true };

    expect(rowsOf(id, ancient)).toEqual([]);
    expect(progression(tables, itemById(id), ancient)).toEqual([]);
  });

  it('charts for every item the measure its table lists', () => {
    for (const item of DATA.items) {
      const rows = levelTable(tables, item, excellent);
      const series = progression(tables, item, excellent);

      expect(series.map((value) => round1(value))).toEqual(
        rows.map((row) => {
          if (row.kind === 'damage') return row.max;
          return row.kind === 'defense' ? row.defense : row.rise;
        }),
      );
    }
  });

  it('shows half of the base defense, as the old table wrote it by hand', () => {
    expect(tables.defenseDisplayFactor).toBe(0.5);
    for (let defense = 0; defense <= 1000; defense++) {
      expect(displayedDefense(tables, defense)).toBe(defense / 2);
    }
  });
});

describe('refinementCurve', () => {
  const curve = refinementCurve(tables, tierLabels);

  it('has seven series of sixteen values', () => {
    expect(curve.series.map((series) => series.tier)).toEqual([1, 2, 3, 4, 5, 6, 7]);
    expect(curve.series.map((series) => series.label)).toEqual(tierLabels);
    for (const series of curve.series) expect(series.values).toHaveLength(16);
    // Tier 1: 8 + table row; tier 7: 25 + table row.
    expect(curve.series[0]?.values.slice(0, 2)).toEqual([8, 8.1]);
    expect(curve.series[0]?.values[15]).toBe(20);
    expect(curve.series[6]?.values[0]).toBe(25);
    expect(curve.series[6]?.values[15]).toBe(62.5);
  });

  it('gives the drop levels and the rises of the first and the last tier', () => {
    expect(curve.tiers).toHaveLength(7);
    expect(curve.tiers[0]).toEqual({
      tier: 1,
      minimumDropLevel: 0,
      maximumDropLevel: 20,
      weapon: { at0: 8, at13: 15.9, at15: 20 },
      magic: { at0: 13, at13: 25.8, at15: 32.5 },
    });
    expect(curve.tiers[1]).toMatchObject({ minimumDropLevel: 21, maximumDropLevel: 40 });
    expect(curve.tiers[6]).toEqual({
      tier: 7,
      minimumDropLevel: 141,
      maximumDropLevel: null,
      weapon: { at0: 25, at13: 49.5, at15: 62.5 },
      magic: { at0: 45, at13: 89.2, at15: 112.5 },
    });
  });

  it('gives the excellent factor and the damage cap', () => {
    expect(curve.excellentFactors.map((point) => point.level)).toEqual([0, 3, 5, 7, 9, 11, 13, 15]);
    expect(curve.excellentFactors[0]).toEqual({ level: 0, percent: 25 });
    expect(curve.excellentFactors[7]).toEqual({ level: 15, percent: 75 });
    expect(curve.damageIncreaseCapPercent).toBe(250);
  });
});
