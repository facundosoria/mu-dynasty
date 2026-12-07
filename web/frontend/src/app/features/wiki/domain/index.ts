/** The domain of the wiki: pure functions over the data, without Angular or the DOM. */
// The data types live in data-access, which cannot import a feature.
export type * from '@data-access/wiki';
export { CLASS_KEYS, parseWikiData } from '@data-access/wiki';
export { ITEM_GROUP_NUMBERS, resolveAncientPieces, type AncientPiece } from './ancient';
export {
  GROUP_KEYS,
  catalogTypes,
  filterItems,
  groupItems,
  type CatalogFilters,
  type CatalogFlag,
  type Grouping,
  type ItemGroup,
} from './catalog';
export {
  armorDefense,
  displayedDefense,
  durability,
  excellentFactor,
  hasRise,
  magicRiseOfHybrid,
  requirement,
  round1,
  scepterRise,
  setBonusMultiplier,
  shieldDefenseRate,
  strengthRequirement,
  weaponDamage,
  weaponRise,
  type DamageRange,
} from './formulas';
export { glowFor, iconPath } from './icons';
export { nextOption, toggleAncient, toggleExcellent } from './item-options';
export {
  computeStats,
  dealsDamage,
  measureAt,
  progression,
  type LevelMeasure,
  type StatKey,
  type StatRow,
} from './item-stats';
export { levelTable, type LevelRow } from './level-table';
export {
  refinementCurve,
  type CurveData,
  type ExcellentFactorPoint,
  type RisePoints,
  type TierRise,
  type TierSeries,
} from './refinement-curve';
export {
  compareSet,
  setOfItem,
  sortSets,
  type SetBonusLevel,
  type SetComparison,
  type SetPiece,
} from './set-bonus';
export {
  BASE_CONFIG,
  LEVELS,
  MAX_LEVEL,
  MAX_OPTION,
  clampLevel,
  normalizeConfig,
  type SimulationConfig,
} from './simulation';
export { ancientSlug, itemIdFromSlug, itemSlug, setNumberFromSlug, setSlug } from './slugs';
