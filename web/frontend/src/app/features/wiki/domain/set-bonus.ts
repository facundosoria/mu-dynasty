import type { ItemSet, WikiItem, WikiTables } from '@data-access/wiki';
import { armorDefense, setBonusMultiplier } from './formulas';
import { LEVELS } from './simulation';

/** The levels the comparator lists with their multiplier. */
const BONUS_LEVELS: readonly number[] = [10, 11, 12, 13, 14, 15];

export interface SetPiece {
  readonly item: WikiItem;
  readonly defense: number;
}

export interface SetBonusLevel {
  readonly level: number;
  readonly multiplier: number;
  /** Defense of the complete set at that level. */
  readonly defense: number;
}

export interface SetComparison {
  readonly level: number;
  readonly pieces: readonly SetPiece[];
  /** The defense of the pieces added up, without the set bonus. */
  readonly looseDefense: number;
  readonly multiplier: number;
  /** The defense of the complete set. */
  readonly setDefense: number;
  /** What the set bonus adds. */
  readonly bonusDefense: number;
  /** From +0 to +15. */
  readonly looseSeries: readonly number[];
  readonly setSeries: readonly number[];
  readonly bonusLevels: readonly SetBonusLevel[];
}

/** The first set that has the item. */
export function setOfItem(sets: readonly ItemSet[], itemId: string): ItemSet | undefined {
  return sets.find((set) => set.pieces.includes(itemId));
}

/** Sets by tier and then by name, as the comparator lists them. */
export function sortSets(sets: readonly ItemSet[]): ItemSet[] {
  return [...sets].sort((a, b) => a.tier - b.tier || a.name.localeCompare(b.name, 'es'));
}

/**
 * The loose pieces of a set against the complete set, without excellent, ancient or option.
 * A piece that is not in the catalog is left out.
 */
export function compareSet(
  tables: WikiTables,
  set: ItemSet,
  itemsById: ReadonlyMap<string, WikiItem>,
  level: number,
): SetComparison {
  const items = set.pieces.flatMap((id) => itemsById.get(id) ?? []);
  const defenseOf = (item: WikiItem, at: number): number =>
    armorDefense(tables, item, at, false, false, 0);
  const sumAt = (at: number): number => items.reduce((sum, item) => sum + defenseOf(item, at), 0);
  const completeAt = (at: number): number => Math.floor(sumAt(at) * setBonusMultiplier(tables, at));

  const looseDefense = sumAt(level);
  const setDefense = completeAt(level);
  return {
    level,
    pieces: items.map((item) => ({ item, defense: defenseOf(item, level) })),
    looseDefense,
    multiplier: setBonusMultiplier(tables, level),
    setDefense,
    bonusDefense: setDefense - looseDefense,
    looseSeries: LEVELS.map(sumAt),
    setSeries: LEVELS.map(completeAt),
    bonusLevels: BONUS_LEVELS.map((at) => ({
      level: at,
      multiplier: setBonusMultiplier(tables, at),
      defense: completeAt(at),
    })),
  };
}
