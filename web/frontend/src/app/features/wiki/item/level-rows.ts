import { formatNumber } from '@shared/util';
import type { LevelRow } from '../domain';
import { NONE, percent } from '../shared/texts';

const COLUMNS: Readonly<Record<LevelRow['kind'], readonly string[]>> = {
  damage: [$localize`Daño mín.`, $localize`Daño máx.`, $localize`Rise`],
  defense: [$localize`Defensa`, $localize`Mostrada`, $localize`Rise`],
  rise: [$localize`Rise`],
};

function figures(row: LevelRow): readonly string[] {
  const rise = row.rise === null ? NONE : percent(row.rise);
  switch (row.kind) {
    case 'damage':
      return [formatNumber(row.min), formatNumber(row.max), rise];
    case 'defense':
      return [formatNumber(row.defense), formatNumber(row.displayed), rise];
    case 'rise':
      return [rise];
  }
}

export interface LevelTableText {
  readonly columns: readonly string[];
  readonly rows: readonly { readonly level: number; readonly figures: readonly string[] }[];
}

/** The level table as it is written; the kind of its rows says which columns it has. */
export function levelTableText(rows: readonly LevelRow[]): LevelTableText {
  const [first] = rows;
  return {
    columns: first ? COLUMNS[first.kind] : [],
    rows: rows.map((row) => ({ level: row.level, figures: figures(row) })),
  };
}
