import { formatNumber } from '@shared/util';

/** «Nivel 400 · Master 212»; without master levels, the level alone. */
export function levelText(level: number, masterLevel: number): string {
  const base = $localize`Nivel ${formatNumber(level)}:level:`;
  return masterLevel > 0
    ? $localize`${base}:level: · Master ${formatNumber(masterLevel)}:master:`
    : base;
}
