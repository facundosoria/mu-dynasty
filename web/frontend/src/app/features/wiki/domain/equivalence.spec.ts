/**
 * The domain against the JavaScript of the old wiki: every item, level, quality and option,
 * with `Object.is` and no tolerance. The only differences allowed are the two corrections the
 * user decided on 2026-11-30. Each test states how many cases they touch.
 *
 * 1. Scepter rise of the 10 scepters when ancient.
 *    Old: without the ancient part. New: the old excellent rise plus 1 or 2
 *    (`ANCIENT_SCEPTER_BONUS`). Why: the server adds it (ItemPowerUpFactory.AddParts for
 *    Stats.ScepterRise; the "sceptre" profile takes the ancient terms of the default one).
 * 2. Chart of rings, pendants, transformation rings, ammunition and orbs.
 *    Old: sixteen zeros. New: no series. Why: nothing of theirs grows with the level.
 * 3. Level table of those items.
 *    Old: a «Defensa» from +0 to +15 which they do not have. New: no rows.
 * 4. Level table of the three books.
 *    Old: defense, displayed defense and rise. New: the rise only. Why: they have no defense,
 *    and their chart already showed the rise.
 */
import type { Requirements, WeaponItem, WikiItem } from '@data-access/wiki';
import { describe, expect, it } from 'vitest';
import * as legacy from './__legacy__/stats.legacy.js';
import {
  armorDefense,
  displayedDefense,
  durability,
  excellentFactor,
  magicRiseOfHybrid,
  requirement,
  round1,
  scepterRise,
  setBonusMultiplier,
  shieldDefenseRate,
  strengthRequirement,
  weaponDamage,
  weaponRise,
} from './formulas';
import { computeStats, progression, type StatKey, type StatRow } from './item-stats';
import { levelTable, type LevelRow } from './level-table';
import { DATA } from './real-data.testing';
import { LEVELS, MAX_LEVEL, type SimulationConfig } from './simulation';

const { tables, items } = DATA;
legacy.initTables(tables);

/** The key that replaces each label of the original. */
const KEY_OF_LABEL: Readonly<Record<string, StatKey>> = {
  'Dano minimo': 'minDamage',
  'Dano maximo': 'maxDamage',
  'Rise de arma': 'weaponRise',
  'Rise magico': 'magicRise',
  'Scepter rise': 'scepterRise',
  'Velocidad de ataque': 'attackSpeed',
  'Defensa base': 'defense',
  'Defensa mostrada': 'displayedDefense',
  'Tasa de defensa': 'defenseRate',
  'Aumento de dano': 'damageIncrease',
  Absorcion: 'damageAbsorb',
  'Nivel requerido': 'requiredLevel',
  Fuerza: 'requiredStrength',
  Agilidad: 'requiredAgility',
  Energia: 'requiredEnergy',
  Vitalidad: 'requiredVitality',
  Comando: 'requiredLeadership',
  Durabilidad: 'durability',
};

/** Normal, excellent, and excellent with ancient. */
const QUALITIES = [
  { excellent: false, ancient: false },
  { excellent: true, ancient: false },
  { excellent: true, ancient: true },
];
/** The functions also take the flags apart, so they are compared with ancient alone too. */
const FLAGS: readonly (readonly [boolean, boolean])[] = [
  [false, false],
  [true, false],
  [true, true],
  [false, true],
];
const OPTIONS = [0, 4];
const REQUIREMENTS: readonly (keyof Requirements)[] = [
  'level',
  'strength',
  'agility',
  'energy',
  'vitality',
  'leadership',
];

const weapons = items.filter((item): item is WeaponItem => item.kind === 'weapon');

/** What an ancient scepter now adds: `trunc((2 + trunc((dropLevel + 30) / 60)) / 2)`, by hand. */
const ANCIENT_SCEPTER_BONUS: Readonly<Partial<Record<string, number>>> = {
  '2-8': 1, // Battle Scepter, drop level 54
  '2-9': 1, // Master Scepter, 72
  '2-10': 1, // Great Scepter, 82
  '2-11': 2, // Lord Scepter, 98
  '2-12': 2, // Great Lord Scepter, 140
  '2-13': 2, // Divine Scepter of Archangel, 150
  '2-14': 2, // Soleil Scepter, 146
  '2-15': 2, // Shining Scepter, 110
  '2-17': 2, // Absolute Scepter, 135
  '2-18': 2, // Stryker Scepter, 147
};

/** Bolt, Arrows and Shotgun Shells. */
const AMMUNITION = new Set(['4-7', '4-15', '4-26']);
const BOOKS = new Set(['5-21', '5-22', '5-23']);
const KINDS_WITHOUT_MEASURE = new Set(['ring', 'pendant', 'transformation', 'orb']);

/** Whether neither a table nor a chart is shown for the item any more. */
function lostTableAndChart(item: WikiItem): boolean {
  return KINDS_WITHOUT_MEASURE.has(item.kind) || AMMUNITION.has(item.id);
}

/**
 * The scepter rise expected now. The old function had no `anc`: an ancient scepter takes the
 * old excellent rise and adds the bonus.
 */
function expectedScepterRise(
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
): number | null {
  const old = legacy.scepterRise(item, level, exc || anc);
  const bonus = ANCIENT_SCEPTER_BONUS[item.id];
  return anc && old !== null && bonus !== undefined ? old + bonus : old;
}

/** The old rows with the scepter correction applied; `corrected` gets the items changed. */
function correctedRows(
  item: WikiItem,
  config: SimulationConfig,
  rows: readonly legacy.LegacyStatRow[],
  corrected: string[],
): legacy.LegacyStatRow[] {
  return rows.map((row) => {
    if (row.label !== 'Scepter rise' || !config.ancient) return row;
    const { level, excellent, ancient } = config;
    const rise = expectedScepterRise(item, level, excellent, ancient);
    const value = legacy.round1(rise) ?? Number.NaN;
    const zero = legacy.round1(legacy.scepterRise(item, 0, false)) ?? Number.NaN;
    if (!Object.is(value, row.value)) corrected.push(item.id);
    return { ...row, value, delta: value - zero };
  });
}

/** What `levelTable` of `app.js` computed for a row, without the corrected cases. */
function compareLevelRow(
  comparison: Comparison,
  item: WikiItem,
  config: SimulationConfig,
  row: LevelRow | undefined,
  where: () => string,
): void {
  const { level, excellent, ancient, option } = config;
  comparison.same(row?.level, level, where);
  comparison.same(
    row?.rise,
    legacy.round1(legacy.weaponRise(item, level, excellent, ancient)),
    where,
  );
  if (item.kind === 'weapon' && item.minDamage > 0) {
    const old = legacy.weaponDamage(item, level, excellent, ancient, option);
    comparison.same(row?.kind === 'damage' ? row.min : row?.kind, old.min, where);
    comparison.same(row?.kind === 'damage' ? row.max : row?.kind, old.max, where);
  } else if (BOOKS.has(item.id)) {
    // Correction 4: the new row has no defense at all.
    comparison.same(
      Object.keys(row ?? {})
        .sort()
        .join(),
      'kind,level,rise',
      where,
    );
    comparison.same(row?.kind, 'rise', where);
  } else {
    const old = legacy.armorDefense(item, level, excellent, ancient, option);
    comparison.same(row?.kind === 'defense' ? row.defense : row?.kind, old, where);
    comparison.same(
      row?.kind === 'defense' ? row.displayed : row?.kind,
      legacy.round1(old / 2),
      where,
    );
  }
}

/** Collects the differences instead of asserting millions of times, which takes minutes. */
class Comparison {
  readonly differences: string[] = [];
  count = 0;

  same(actual: unknown, expected: unknown, where: () => string): void {
    this.count++;
    if (!Object.is(actual, expected)) {
      this.differences.push(`${where()}: ${String(actual)} instead of ${String(expected)}`);
    }
  }

  expectNone(): void {
    expect(this.differences.slice(0, 20)).toEqual([]);
    expect(this.count).toBeGreaterThan(0);
  }
}

/** Calls `visit` for every level and combination of flags of every item given. */
function everyCase<T extends WikiItem>(
  subjects: readonly T[],
  visit: (item: T, level: number, exc: boolean, anc: boolean, where: () => string) => void,
): void {
  for (const item of subjects) {
    for (const level of LEVELS) {
      for (const [exc, anc] of FLAGS) {
        visit(item, level, exc, anc, () => `${item.id} +${String(level)} ${String([exc, anc])}`);
      }
    }
  }
}

function compareRows(
  comparison: Comparison,
  actual: readonly StatRow[],
  expected: readonly legacy.LegacyStatRow[],
  where: () => string,
): void {
  comparison.same(actual.length, expected.length, () => `${where()} rows`);
  expected.forEach((original, index) => {
    const row = actual[index];
    const at = (field: string) => () => `${where()} ${original.label}.${field}`;
    comparison.same(row?.key, KEY_OF_LABEL[original.label], at('key'));
    comparison.same(row?.value, original.value, at('value'));
    comparison.same(row?.delta, original.delta, at('delta'));
    comparison.same(row?.accent, original.accent ?? false, at('accent'));
    comparison.same(row?.highlight, original.highlight ?? false, at('highlight'));
    comparison.same(row?.suffix, original.suffix ?? null, at('suffix'));
  });
}

describe('equivalence with the old wiki', () => {
  it('covers the whole catalog', () => {
    expect(items).toHaveLength(602);
    expect(MAX_LEVEL).toBe(legacy.MAX_LEVEL);
  });

  it('computes the same stat rows for every item and configuration', () => {
    const comparison = new Comparison();
    const labels = new Set<string>();
    const corrected: string[] = [];
    let calls = 0;

    for (const item of items) {
      for (const level of LEVELS) {
        for (const quality of QUALITIES) {
          for (const option of OPTIONS) {
            const config = { level, ...quality, option };
            const expected = legacy.computeStats(item, config);
            const where = () => `${item.id} ${JSON.stringify(config)}`;
            compareRows(
              comparison,
              computeStats(tables, item, config),
              correctedRows(item, config, expected, corrected),
              where,
            );
            for (const row of expected) labels.add(row.label);
            calls++;
          }
        }
      }
    }

    comparison.expectNone();
    expect(calls).toBe(57_792);
    // Correction 1: 10 scepters × 16 levels × 2 options, in the ancient quality.
    expect(corrected).toHaveLength(320);
    expect(new Set(corrected)).toEqual(new Set(Object.keys(ANCIENT_SCEPTER_BONUS)));
    // One key for each label of the original, no more and no less.
    expect([...labels].sort()).toEqual(Object.keys(KEY_OF_LABEL).sort());
    expect(new Set(Object.values(KEY_OF_LABEL)).size).toBe(labels.size);
  });

  it('computes the same progression, except for the items that no longer have one', () => {
    const comparison = new Comparison();
    const removed: string[] = [];

    for (const item of items) {
      for (const quality of QUALITIES) {
        for (const option of OPTIONS) {
          const config = { level: 0, ...quality, option };
          const expected = legacy.progression(item, config);
          const actual = progression(tables, item, config);
          const where = () => `${item.id} ${JSON.stringify(config)}`;
          if (lostTableAndChart(item)) {
            // Correction 2: the old chart was a flat line of zeros.
            expect(expected).toEqual(Array(16).fill(0));
            expect(actual).toEqual([]);
            removed.push(item.id);
            continue;
          }
          comparison.same(actual.length, expected.length, where);
          expected.forEach((value, level) => {
            comparison.same(actual[level], value, () => `${where()} +${String(level)}`);
          });
        }
      }
    }

    comparison.expectNone();
    // 13 rings, 9 pendants, 8 transformation rings, 3 kinds of ammunition and 70 orbs.
    expect(new Set(removed).size).toBe(103);
    expect(removed).toHaveLength(103 * QUALITIES.length * OPTIONS.length);
  });

  it('lists the same level table, except for the items without defense', () => {
    const comparison = new Comparison();
    const without = new Set<string>();

    for (const item of items) {
      for (const quality of QUALITIES) {
        for (const option of OPTIONS) {
          const rows = levelTable(tables, item, { level: 0, ...quality, option });
          const where = () => `${item.id} ${JSON.stringify({ ...quality, option })}`;
          if (lostTableAndChart(item)) {
            // Correction 3: the old table showed a defense for them.
            expect(rows).toEqual([]);
            without.add(item.id);
            continue;
          }
          comparison.same(rows.length, LEVELS.length, where);
          for (const level of LEVELS) {
            const config = { level, ...quality, option };
            compareLevelRow(comparison, item, config, rows[level], where);
          }
        }
      }
    }

    comparison.expectNone();
    expect(without.size).toBe(103);
  });

  it('weaponDamage', () => {
    const comparison = new Comparison();

    everyCase(weapons, (item, level, exc, anc, where) => {
      for (const option of OPTIONS) {
        const actual = weaponDamage(tables, item, level, exc, anc, option);
        const expected = legacy.weaponDamage(item, level, exc, anc, option);
        comparison.same(actual.min, expected.min, where);
        comparison.same(actual.max, expected.max, where);
      }
      comparison.same(
        weaponDamage(tables, item, level, exc, anc).max,
        legacy.weaponDamage(item, level, exc, anc).max,
        where,
      );
    });

    comparison.expectNone();
  });

  it('weaponRise, magicRiseOfHybrid, scepterRise and durability', () => {
    const comparison = new Comparison();
    let corrected = 0;

    everyCase(items, (item, level, exc, anc, where) => {
      comparison.same(
        weaponRise(tables, item, level, exc, anc),
        legacy.weaponRise(item, level, exc, anc),
        where,
      );
      comparison.same(
        magicRiseOfHybrid(tables, item, level, exc, anc),
        legacy.magicRiseOfHybrid(item, level, exc, anc),
        where,
      );
      const scepter = expectedScepterRise(item, level, exc, anc);
      if (!Object.is(scepter, legacy.scepterRise(item, level, exc))) corrected++;
      comparison.same(scepterRise(tables, item, level, exc, anc), scepter, where);
      comparison.same(
        durability(tables, item, level, exc, anc),
        legacy.durability(item, level, exc, anc),
        where,
      );
    });

    comparison.expectNone();
    // Correction 1: 10 scepters × 16 levels, ancient with and without the excellent flag.
    expect(corrected).toBe(320);
  });

  it('armorDefense and shieldDefenseRate', () => {
    const comparison = new Comparison();

    everyCase(items, (item, level, exc, anc, where) => {
      for (const option of [...OPTIONS, undefined]) {
        comparison.same(
          armorDefense(tables, item, level, exc, anc, option),
          legacy.armorDefense(item, level, exc, anc, option),
          where,
        );
        comparison.same(
          shieldDefenseRate(tables, item, level, exc, anc, option),
          legacy.shieldDefenseRate(item, level, exc, anc, option),
          where,
        );
      }
    });

    comparison.expectNone();
  });

  it('requirement and strengthRequirement', () => {
    const comparison = new Comparison();

    everyCase(items, (item, level, exc, anc, where) => {
      for (const stat of REQUIREMENTS) {
        const base = item.requirements[stat];
        for (const isEnergy of [false, true, undefined]) {
          comparison.same(
            requirement(item, base, level, exc, anc, isEnergy),
            legacy.requirement(item, base, level, exc, anc, isEnergy),
            where,
          );
        }
      }
      for (const option of [...OPTIONS, undefined]) {
        comparison.same(
          strengthRequirement(item, level, exc, anc, option),
          legacy.strengthRequirement(item, level, exc, anc, option),
          where,
        );
      }
    });

    comparison.expectNone();
  });

  it('excellentFactor and setBonusMultiplier at every level, and past the last one', () => {
    const comparison = new Comparison();

    for (const level of [...LEVELS, 16, 20]) {
      const where = () => `+${String(level)}`;
      comparison.same(excellentFactor(tables, level), legacy.excellentFactor(level), where);
      comparison.same(setBonusMultiplier(tables, level), legacy.setBonusMultiplier(level), where);
    }

    comparison.expectNone();
  });

  it('displayedDefense and round1', () => {
    const comparison = new Comparison();

    for (let value = 0; value <= 600; value++) {
      const where = () => String(value);
      comparison.same(displayedDefense(tables, value), legacy.displayedDefense(value), where);
      comparison.same(round1(value / 7), legacy.round1(value / 7), where);
    }
    comparison.same(round1(null), legacy.round1(null), () => 'null');

    comparison.expectNone();
  });

  it('also agrees outside the data: a tier without a row and a level without a value', () => {
    const comparison = new Comparison();
    const hybrid = weapons.find((item) => item.magicRiseBase > 0);
    const scepter = weapons.find((item) => item.scepterRise > 0);
    const shield = items.find((item) => item.kind === 'shield');
    if (!hybrid || !scepter || !shield) throw new Error('The data lost a kind of item');
    const beyond: WeaponItem = { ...hybrid, tier: 9 };
    const odd: WeaponItem = { ...scepter, magicPower: 3 };
    const where = () => 'synthetic';

    for (const level of [...LEVELS, 16]) {
      comparison.same(
        weaponRise(tables, beyond, level, true, true),
        legacy.weaponRise(beyond, level, true, true),
        where,
      );
      comparison.same(
        magicRiseOfHybrid(tables, beyond, level, true, false),
        legacy.magicRiseOfHybrid(beyond, level, true, false),
        where,
      );
      comparison.same(
        scepterRise(tables, odd, level, true, false),
        legacy.scepterRise(odd, level, true),
        where,
      );
      comparison.same(
        weaponDamage(tables, hybrid, level, true, true).min,
        legacy.weaponDamage(hybrid, level, true, true).min,
        where,
      );
      comparison.same(
        armorDefense(tables, shield, level, false, false),
        legacy.armorDefense(shield, level, false, false),
        where,
      );
    }

    comparison.expectNone();
  });
});
