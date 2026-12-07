import type { SimulationConfig } from '../simulation';

/** The original takes the items and tables of the data as they come. */
type Item = object;
interface Range {
  min: number;
  max: number;
}
type Quality<T> = (
  item: Item,
  level: number,
  exc: boolean,
  anc: boolean,
  optionLevel?: number,
) => T;

export interface LegacyStatRow {
  label: string;
  value: number;
  delta: number | null;
  accent?: boolean;
  highlight?: boolean;
  suffix?: string;
}

export declare const MAX_LEVEL: number;
export declare function initTables(tables: object): void;
export declare function excellentFactor(level: number): number;
export declare const weaponDamage: Quality<Range>;
export declare const weaponRise: Quality<number | null>;
export declare const magicRiseOfHybrid: Quality<number | null>;
export declare function scepterRise(item: Item, level: number, exc: boolean): number | null;
export declare const armorDefense: Quality<number>;
export declare const shieldDefenseRate: Quality<number | null>;
export declare const durability: Quality<number>;
export declare function requirement(
  item: Item,
  baseValue: number | undefined,
  level: number,
  exc: boolean,
  anc: boolean,
  isEnergy?: boolean,
): number;
export declare const strengthRequirement: Quality<number>;
export declare function setBonusMultiplier(minimumLevel: number): number;
export declare function displayedDefense(baseDefense: number): number;
export declare function computeStats(
  item: Item,
  config: Partial<SimulationConfig>,
): LegacyStatRow[];
export declare function progression(item: Item, config: Partial<SimulationConfig>): number[];
export declare function round1(value: number | null): number | null;
