import type { Requirements, WeaponItem, WikiItem, WikiTables } from '@data-access/wiki';
import {
  armorDefense,
  displayedDefense,
  durability,
  magicRiseOfHybrid,
  requirement,
  round1,
  scepterRise,
  shieldDefenseRate,
  strengthRequirement,
  weaponDamage,
  weaponRise,
} from './formulas';
import { BASE_CONFIG, LEVELS, type SimulationConfig } from './simulation';

/** What a row measures. The interface writes the label. */
export type StatKey =
  | 'minDamage'
  | 'maxDamage'
  | 'weaponRise'
  | 'magicRise'
  | 'scepterRise'
  | 'attackSpeed'
  | 'defense'
  | 'displayedDefense'
  | 'defenseRate'
  | 'durability'
  | 'damageIncrease'
  | 'damageAbsorb'
  | 'requiredLevel'
  | 'requiredStrength'
  | 'requiredAgility'
  | 'requiredEnergy'
  | 'requiredVitality'
  | 'requiredLeadership';

export interface StatRow {
  readonly key: StatKey;
  readonly value: number;
  /** Difference with +0 without options; null for a value that no configuration changes. */
  readonly delta: number | null;
  readonly accent: boolean;
  readonly highlight: boolean;
  readonly suffix: '%' | null;
}

type RowStyle = Partial<Pick<StatRow, 'accent' | 'highlight' | 'suffix'>>;

function row(key: StatKey, value: number, base: number | null, style: RowStyle = {}): StatRow {
  return {
    key,
    value,
    delta: base === null ? null : value - base,
    accent: false,
    highlight: false,
    suffix: null,
    ...style,
  };
}

const ACCENT: RowStyle = { accent: true };
const RISE: RowStyle = { suffix: '%', accent: true, highlight: true };
const PERCENT: RowStyle = { suffix: '%' };

/** Whether the item is shown by its damage: books and ammunition have none. */
export function dealsDamage(item: WikiItem): item is WeaponItem {
  return item.kind === 'weapon' && item.minDamage > 0;
}

function damageRows(tables: WikiTables, item: WikiItem, config: SimulationConfig): StatRow[] {
  if (!dealsDamage(item)) return [];
  const { level, excellent, ancient, option } = config;
  const now = weaponDamage(tables, item, level, excellent, ancient, option);
  const zero = weaponDamage(tables, item, BASE_CONFIG.level, false, false, 0);
  return [row('minDamage', now.min, zero.min, ACCENT), row('maxDamage', now.max, zero.max, ACCENT)];
}

/** A rounded rise row, or none when the item has no such rise. */
function riseRows(
  key: StatKey,
  rise: (config: SimulationConfig) => number | null,
  config: SimulationConfig,
  style: RowStyle,
): StatRow[] {
  const now = rise(config);
  const zero = rise(BASE_CONFIG);
  if (now === null || zero === null) return [];
  return [row(key, round1(now), round1(zero), style)];
}

function allRiseRows(tables: WikiTables, item: WikiItem, config: SimulationConfig): StatRow[] {
  const mainKey = item.kind === 'weapon' && item.riseKind === 'magic' ? 'magicRise' : 'weaponRise';
  return [
    ...riseRows(
      mainKey,
      (c) => weaponRise(tables, item, c.level, c.excellent, c.ancient),
      config,
      RISE,
    ),
    ...riseRows(
      'magicRise',
      (c) => magicRiseOfHybrid(tables, item, c.level, c.excellent, c.ancient),
      config,
      RISE,
    ),
    ...riseRows(
      'scepterRise',
      (c) => scepterRise(tables, item, c.level, c.excellent, c.ancient),
      config,
      PERCENT,
    ),
  ];
}

function defenseRows(tables: WikiTables, item: WikiItem, config: SimulationConfig): StatRow[] {
  if (!('defense' in item)) return [];
  const { level, excellent, ancient, option } = config;
  const now = armorDefense(tables, item, level, excellent, ancient, option);
  const zero = armorDefense(tables, item, 0, false, false, 0);
  const rows = [
    row('defense', now, zero, ACCENT),
    row(
      'displayedDefense',
      round1(displayedDefense(tables, now)),
      round1(displayedDefense(tables, zero)),
    ),
  ];
  const rate = shieldDefenseRate(tables, item, level, excellent, ancient, option);
  if (rate !== null) {
    rows.push(row('defenseRate', rate, shieldDefenseRate(tables, item, 0, false, false, 0)));
  }
  return rows;
}

function wingRows(item: WikiItem): StatRow[] {
  if (item.kind !== 'wing') return [];
  const rows: StatRow[] = [];
  if (item.damageIncrease) {
    rows.push(row('damageIncrease', item.damageIncrease, null, PERCENT));
  }
  if (item.damageAbsorb) rows.push(row('damageAbsorb', item.damageAbsorb, null, PERCENT));
  return rows;
}

const REQUIREMENT_KEYS: readonly (readonly [keyof Requirements, StatKey])[] = [
  ['strength', 'requiredStrength'],
  ['agility', 'requiredAgility'],
  ['energy', 'requiredEnergy'],
  ['vitality', 'requiredVitality'],
  ['leadership', 'requiredLeadership'],
];

/** Orbs and scrolls cannot be refined: their requirements are shown as they are. */
function orbRows({ requirements }: WikiItem): StatRow[] {
  const rows: StatRow[] = [];
  const keys: typeof REQUIREMENT_KEYS = [['level', 'requiredLevel'], ...REQUIREMENT_KEYS];
  for (const [stat, key] of keys) {
    const value = requirements[stat];
    // The old wiki does not list a vitality requirement for orbs.
    if (value && stat !== 'vitality') rows.push(row(key, value, null));
  }
  return rows;
}

function requirementRows(tables: WikiTables, item: WikiItem, config: SimulationConfig): StatRow[] {
  const { level, excellent, ancient, option } = config;
  const rows = [
    row(
      'durability',
      durability(tables, item, level, excellent, ancient),
      durability(tables, item, 0, false, false),
    ),
  ];
  if (item.requirements.level) {
    rows.push(row('requiredLevel', item.requirements.level, null));
  }
  for (const [stat, key] of REQUIREMENT_KEYS) {
    const base = item.requirements[stat];
    if (!base) continue;
    if (stat === 'strength') {
      rows.push(
        row(
          key,
          strengthRequirement(item, level, excellent, ancient, option),
          strengthRequirement(item, 0, false, false),
        ),
      );
      continue;
    }
    const isEnergy = stat === 'energy';
    rows.push(
      row(
        key,
        requirement(item, base, level, excellent, ancient, isEnergy),
        requirement(item, base, 0, false, false, isEnergy),
      ),
    );
  }
  return rows;
}

/** Every stat of an item in a configuration, in the order they are shown. */
export function computeStats(
  tables: WikiTables,
  item: WikiItem,
  config: SimulationConfig,
): StatRow[] {
  const attackSpeed =
    item.kind === 'weapon' && item.attackSpeed ? [row('attackSpeed', item.attackSpeed, null)] : [];
  const rows = [
    ...damageRows(tables, item, config),
    ...allRiseRows(tables, item, config),
    ...attackSpeed,
    ...defenseRows(tables, item, config),
    ...wingRows(item),
  ];
  const rest = item.kind === 'orb' ? orbRows(item) : requirementRows(tables, item, config);
  return [...rows, ...rest];
}

/**
 * What the level table and the chart of an item show at one level. Both read it from here, so
 * they always agree.
 */
export type LevelMeasure =
  | { readonly kind: 'damage'; readonly min: number; readonly max: number }
  | { readonly kind: 'defense'; readonly defense: number }
  | { readonly kind: 'rise'; readonly rise: number };

/**
 * The damage of what deals it, the defense of what has it and otherwise the rise, which only
 * the books have. Null for jewelry, transformation rings, ammunition and orbs: they have
 * nothing that grows with the level, so they get no table and no chart.
 */
export function measureAt(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  { excellent, ancient, option }: SimulationConfig,
): LevelMeasure | null {
  if (dealsDamage(item)) {
    return { kind: 'damage', ...weaponDamage(tables, item, level, excellent, ancient, option) };
  }
  if ('defense' in item) {
    const defense = armorDefense(tables, item, level, excellent, ancient, option);
    return { kind: 'defense', defense };
  }
  const rise = weaponRise(tables, item, level, excellent, ancient);
  return rise === null ? null : { kind: 'rise', rise };
}

function chartValue(measure: LevelMeasure): number {
  switch (measure.kind) {
    case 'damage':
      return measure.max;
    case 'defense':
      return measure.defense;
    case 'rise':
      return measure.rise;
  }
}

/**
 * The main series of an item over the sixteen levels, for the charts; empty for an item
 * without a measure. The level of the configuration is not used.
 */
export function progression(
  tables: WikiTables,
  item: WikiItem,
  config: SimulationConfig,
): number[] {
  return LEVELS.flatMap((level) => {
    const measure = measureAt(tables, item, level, config);
    return measure ? [chartValue(measure)] : [];
  });
}
