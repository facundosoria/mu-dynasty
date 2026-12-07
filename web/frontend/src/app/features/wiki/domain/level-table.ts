import type { WikiItem, WikiTables } from '@data-access/wiki';
import { displayedDefense, round1, weaponRise } from './formulas';
import { measureAt } from './item-stats';
import { LEVELS, type SimulationConfig } from './simulation';

interface LevelRowBase {
  readonly level: number;
  /** Rounded to one decimal; null for an item without rise. */
  readonly rise: number | null;
}

export type LevelRow =
  | (LevelRowBase & { readonly kind: 'damage'; readonly min: number; readonly max: number })
  | (LevelRowBase & {
      readonly kind: 'defense';
      readonly defense: number;
      readonly displayed: number;
    })
  /** A book: the rise is all it has. */
  | { readonly kind: 'rise'; readonly level: number; readonly rise: number };

/**
 * The sixteen rows of the level table of an item, for the options of the configuration; its
 * level is not used. The kind of the rows says which columns there are. An item without a
 * measure (`measureAt`) has no rows: its card shows no table.
 */
export function levelTable(
  tables: WikiTables,
  item: WikiItem,
  config: SimulationConfig,
): LevelRow[] {
  return LEVELS.flatMap((level): LevelRow[] => {
    const measure = measureAt(tables, item, level, config);
    if (!measure) return [];
    if (measure.kind === 'rise') return [{ kind: 'rise', level, rise: round1(measure.rise) }];
    const rise = round1(weaponRise(tables, item, level, config.excellent, config.ancient));
    if (measure.kind === 'damage') return [{ ...measure, level, rise }];
    const displayed = round1(displayedDefense(tables, measure.defense));
    return [{ ...measure, level, displayed, rise }];
  });
}
