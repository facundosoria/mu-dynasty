import type { LevelTable, WikiTables } from '@data-access/wiki';
import { excellentFactor, round1 } from './formulas';

/** The levels the table of the excellent factor shows. */
const FACTOR_LEVELS: readonly number[] = [0, 3, 5, 7, 9, 11, 13, 15];

export interface TierSeries {
  readonly tier: number;
  readonly label: string;
  /** Total physical rise from +0 to +15, not rounded. */
  readonly values: readonly number[];
}

/** A rise at +0, +13 and +15. */
export interface RisePoints {
  readonly at0: number;
  readonly at13: number;
  readonly at15: number;
}

export interface TierRise {
  readonly tier: number;
  readonly minimumDropLevel: number;
  /** Null for the last tier, which has no upper limit. */
  readonly maximumDropLevel: number | null;
  readonly weapon: RisePoints;
  readonly magic: RisePoints;
}

export interface ExcellentFactorPoint {
  readonly level: number;
  /** Rounded percentage of the own value of the item. */
  readonly percent: number;
}

export interface CurveData {
  readonly series: readonly TierSeries[];
  readonly tiers: readonly TierRise[];
  readonly excellentFactors: readonly ExcellentFactorPoint[];
  /** Where the sum of rise, excellent, sockets and wings stops counting. */
  readonly damageIncreaseCapPercent: number;
}

function risePoints(base: number, row: LevelTable | undefined): RisePoints {
  return {
    at0: base,
    at13: round1(base + (row?.[13] ?? Number.NaN)),
    at15: round1(base + (row?.[15] ?? Number.NaN)),
  };
}

/** Everything the refinement screen shows. */
export function refinementCurve(tables: WikiTables, tierLabels: readonly string[]): CurveData {
  const series = tables.weaponRiseByLevel.map((row, index): TierSeries => {
    const base = tables.weaponRiseByTier[index + 1] ?? Number.NaN;
    return {
      tier: index + 1,
      label: tierLabels[index] ?? '',
      values: row.map((value) => value + base),
    };
  });

  const limits = tables.tierMaximumDropLevel;
  // The entry 0 of the tables by tier is unused.
  const tiers = tables.weaponRiseByTier.slice(1).map((base, index, all): TierRise => {
    const previous = limits[index - 1];
    return {
      tier: index + 1,
      minimumDropLevel: previous === undefined ? 0 : previous + 1,
      maximumDropLevel: index === all.length - 1 ? null : (limits[index] ?? null),
      weapon: risePoints(base, tables.weaponRiseByLevel[index]),
      magic: risePoints(
        tables.magicRiseByTier[index + 1] ?? Number.NaN,
        tables.magicRiseByLevel[index],
      ),
    };
  });

  return {
    series,
    tiers,
    excellentFactors: FACTOR_LEVELS.map((level) => ({
      level,
      percent: Math.round(excellentFactor(tables, level) * 100),
    })),
    damageIncreaseCapPercent: tables.physicalAttackDamageIncreaseCap * 100,
  };
}
