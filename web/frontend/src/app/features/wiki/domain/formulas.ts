/**
 * The formulas of the old wiki (`docs/wiki/js/stats.js`), themselves ports of the server.
 * The order of the operations and every `Math.trunc` (the integer divisions of C#) are kept
 * as they are: `equivalence.spec.ts` demands the very same numbers, except for the cases it
 * lists as corrections.
 */
import type { LevelTable, WeaponItem, WikiItem, WikiTables } from '@data-access/wiki';
import { MAX_LEVEL } from './simulation';

const tr = Math.trunc;

/** A level out of the table gives `NaN`, as in the original. */
function at(table: LevelTable | undefined, level: number): number {
  return table?.[level] ?? Number.NaN;
}

/** The row of a tier; a tier without a row of its own takes the last one. */
function tierRow(rows: readonly LevelTable[], tier: number): LevelTable | undefined {
  return rows[tier - 1] ?? rows[rows.length - 1];
}

/**
 * What an excellent item adds to its own base value, as a fraction of it.
 * Source: ItemPowerUpFactory.GetExcellentBonusFactor.
 */
export function excellentFactor(tables: WikiTables, level: number): number {
  const { baseBonus, bonusPerRefinement, curveRatio } = tables.excellent;
  const l = Math.min(level, MAX_LEVEL);
  const curve = (Math.pow(curveRatio, l) - 1) / (Math.pow(curveRatio, MAX_LEVEL) - 1);
  return baseBonus + bonusPerRefinement * curve;
}

/** The drop level, which grows with the refinement. Source: ItemExtensions.CalculateDropLevel. */
function effectiveDropLevel(item: WikiItem, level: number, exc: boolean, anc: boolean): number {
  // Books grow by one drop level per item level, everything else by three.
  const excellentBonus = exc ? 25 : 0;
  return (
    item.dropLevel + (item.weaponType === 'Libro' ? 1 : 3) * level + (anc ? 30 : excellentBonus)
  );
}

function ancientDropLevel(item: WikiItem): number {
  return item.dropLevel + 30;
}

export interface DamageRange {
  readonly min: number;
  readonly max: number;
}

/**
 * The damage of a weapon. The flat bonus is the same for all of them.
 * Source: Weapons.cs DamageIncreaseByLevel + ItemPowerUpFactory (excellent and ancient).
 */
export function weaponDamage(
  tables: WikiTables,
  item: WeaponItem,
  level: number,
  exc: boolean,
  anc: boolean,
  optionLevel = 0,
): DamageRange {
  let add = at(tables.damageIncreaseByLevel, level) + optionLevel * 4;
  if (exc || anc) {
    add += tr(item.minDamage * excellentFactor(tables, level));
  }
  if (anc) {
    add += 5 + tr(ancientDropLevel(item) / 40);
  }
  return { min: item.minDamage + add, max: item.maxDamage + add };
}

/**
 * The excellent part of a magic (or scepter) rise. The server works on twice the rise and
 * halves the result with integer divisions. Books are not proportional.
 * Source: ItemPowerUpFactory.AddParts.
 */
function excellentMagicRise(
  tables: WikiTables,
  item: WeaponItem,
  base: number,
  level: number,
): number {
  const doubled = base * 2;
  const part =
    item.weaponType === 'Libro'
      ? tr((doubled * 25) / item.dropLevel) + 5
      : tr(doubled * excellentFactor(tables, level));
  return tr(part / 2);
}

/** Whether the item is a weapon with a rise percentage. */
export function hasRise(item: WikiItem): item is WeaponItem {
  return item.kind === 'weapon' && item.riseKind !== 'none';
}

/** What an ancient item adds to a magic (or scepter) rise: the ancient part, halved. */
function ancientMagicRise(item: WeaponItem): number {
  return tr((2 + tr(ancientDropLevel(item) / 60)) / 2);
}

/**
 * The rise percentage of a weapon, or null for what has none.
 * Source: Weapons.cs AddWeaponRise and AddMagicRise + WeaponRiseIncreaseByLevel by tier.
 */
export function weaponRise(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
): number | null {
  if (!hasRise(item)) return null;
  const rows = item.riseKind === 'weapon' ? tables.weaponRiseByLevel : tables.magicRiseByLevel;
  let value = item.riseBase + (tierRow(rows, item.tier)?.[level] ?? 0);
  if (exc || anc) {
    // The physical part is not truncated; the magic one is.
    value +=
      item.riseKind === 'magic'
        ? excellentMagicRise(tables, item, item.riseBase, level)
        : item.riseBase * excellentFactor(tables, level);
  }
  if (anc && item.riseKind === 'magic') {
    value += ancientMagicRise(item);
  }
  return value;
}

/**
 * The extra magic rise of the magic swords of the Magic Gladiator (PowerSlash), which have
 * both. Source: Weapons.cs, PowerSlash branch.
 */
export function magicRiseOfHybrid(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
): number | null {
  if (item.kind !== 'weapon' || !item.magicRiseBase) return null;
  const row = tierRow(tables.magicRiseByLevel, item.tier);
  let value = item.magicRiseBase + (row?.[level] ?? 0);
  if (exc || anc) value += excellentMagicRise(tables, item, item.magicRiseBase, level);
  return value;
}

/**
 * The classic scepter rise of the Dark Lord, derived from the magic power of the scepter.
 * Unlike the old wiki, an ancient scepter adds the ancient part, as the server does:
 * ItemPowerUpFactory.AddParts, with the ancient terms that the "sceptre" profile of
 * BuiltInItemStatProfiles takes from the default one.
 */
export function scepterRise(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
): number | null {
  if (item.kind !== 'weapon' || !item.scepterRise) return null;
  const table = item.magicPower % 2 === 0 ? tables.scepterRiseEven : tables.scepterRiseOdd;
  let value = item.scepterRise + (table[level] ?? 0);
  if (exc || anc) value += excellentMagicRise(tables, item, tr(item.scepterRise), level);
  if (anc) value += ancientMagicRise(item);
  return value;
}

/** Third wings (level 400) have a table of their own: WingsInitializerBase.CreateWing. */
function defenseTable(tables: WikiTables, item: WikiItem): LevelTable {
  if (item.kind === 'shield') return tables.shieldDefenseByLevel;
  if (item.kind !== 'wing') return tables.defenseIncreaseByLevel;
  return item.requirements.level === 400
    ? tables.wingDefenseByLevelThird
    : tables.wingDefenseByLevel;
}

/**
 * The base defense of a piece. The game shows half of it (`displayedDefense`).
 * Source: ArmorInitializerBase DefenseIncreaseByLevel + ItemPowerUpFactory.
 */
export function armorDefense(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
  optionLevel = 0,
): number {
  const isShield = item.kind === 'shield';
  const defense = 'defense' in item ? item.defense : 0;
  let value = defense + at(defenseTable(tables, item), level) + optionLevel * 4;
  // Shields get no excellent defense, only the ancient part.
  if (exc || anc) {
    const add = isShield ? 0 : tr(defense * excellentFactor(tables, level));
    value += add;
    if (anc && !isShield) {
      const ad = ancientDropLevel(item);
      value += 2 + tr(((defense + add) * 3) / ad) + tr(ad / 30);
    }
    if (anc && isShield) {
      value += 2 + tr(((defense + level) * 20) / ancientDropLevel(item));
    }
  }
  return value;
}

/** The defense rate of a shield, or null for what has none. */
export function shieldDefenseRate(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
  optionLevel = 0,
): number | null {
  if (!('defenseRate' in item) || !item.defenseRate) return null;
  let value = item.defenseRate + at(tables.defenseIncreaseByLevel, level) + optionLevel * 5;
  if (exc || anc) value += tr((item.defenseRate * 25) / item.dropLevel) + 5;
  return value;
}

/** Source: ItemExtensions (+20 ancient, +15 excellent). */
export function durability(
  tables: WikiTables,
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
): number {
  const excellentBonus = exc ? 15 : 0;
  return item.durability + at(tables.durabilityByLevel, level) + (anc ? 20 : excellentBonus);
}

/** The requirement of a stat, which grows with the refinement. Source: ItemExtensions. */
export function requirement(
  item: WikiItem,
  baseValue: number | undefined,
  level: number,
  exc: boolean,
  anc: boolean,
  isEnergy = false,
): number {
  if (!baseValue) return 0;
  const dl = effectiveDropLevel(item, level, exc, anc);
  const percent = isEnergy && item.weaponType !== 'Libro' ? 4 : 3;
  return tr((percent * dl * baseValue) / 100) + 20;
}

/** Only the strength requirement grows with the option: 5 per level on armor, 4 elsewhere. */
export function strengthRequirement(
  item: WikiItem,
  level: number,
  exc: boolean,
  anc: boolean,
  optionLevel = 0,
): number {
  const value = requirement(item, item.requirements.strength, level, exc, anc);
  const perOption = ['armor', 'gloves', 'boots'].includes(item.kind) ? 5 : 4;
  return value ? value + optionLevel * perOption : 0;
}

/**
 * The defense multiplier of a complete set. It takes the lowest level of the set.
 * Source: ArmorInitializerBase.BuildSets + ItemPowerUpFactory.
 */
export function setBonusMultiplier(tables: WikiTables, minimumLevel: number): number {
  if (minimumLevel < tables.setBonusMinimumLevel) return 1;
  return 1 + (minimumLevel - (tables.setBonusMinimumLevel - 1)) * tables.setBonusPerLevel;
}

/** The defense the client shows: half of the base one. */
export function displayedDefense(tables: WikiTables, baseDefense: number): number {
  return baseDefense * tables.defenseDisplayFactor;
}

/** One decimal, as the wiki shows numbers. */
export function round1(value: number): number;
export function round1(value: number | null): number | null;
export function round1(value: number | null): number | null {
  return value === null ? value : Math.round(value * 10) / 10;
}
