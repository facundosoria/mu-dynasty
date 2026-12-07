import type { WikiItem } from '@data-access/wiki';
import type { SimulationConfig } from './simulation';

/** The levels at which the glow of an icon changes. */
const GLOWS: readonly number[] = [0, 3, 5, 7, 9, 11, 13, 15];

export function glowFor(level: number): number {
  return GLOWS.reduce((current, glow) => (level >= glow ? glow : current), 0);
}

function qualitySuffix({ excellent, ancient }: SimulationConfig): string {
  if (ancient) return '_a';
  return excellent ? '_e' : '';
}

export function iconPath(item: WikiItem, config: SimulationConfig): string {
  const { group, number } = item;
  const glow = glowFor(config.level);
  return `/img/items/item_${String(group)}_${String(number)}_${String(glow)}${qualitySuffix(config)}.png`;
}
