/** The shape of `wiki-data.json`, written by `docs/wiki/Build-WikiData.ps1`. */

export const CLASS_KEYS = ['dw', 'dk', 'elf', 'mg', 'dl', 'sum', 'rf'] as const;
export type ClassKey = (typeof CLASS_KEYS)[number];

export const RISE_KINDS = ['weapon', 'magic', 'none'] as const;
export type RiseKind = (typeof RISE_KINDS)[number];

/** A value per item level, from +0 to +15. */
export type LevelTable = readonly number[];

export interface ExcellentCurve {
  readonly baseBonus: number;
  readonly bonusPerRefinement: number;
  readonly curveRatio: number;
}

export interface WikiTables {
  readonly maximumItemLevel: number;
  readonly damageIncreaseByLevel: LevelTable;
  readonly durabilityByLevel: LevelTable;
  readonly defenseIncreaseByLevel: LevelTable;
  readonly shieldDefenseByLevel: LevelTable;
  readonly wingDefenseByLevel: LevelTable;
  readonly wingDefenseByLevelThird: LevelTable;
  readonly staffRiseEven: LevelTable;
  readonly staffRiseOdd: LevelTable;
  readonly scepterRiseEven: LevelTable;
  readonly scepterRiseOdd: LevelTable;
  readonly tierMaximumDropLevel: readonly number[];
  /** Indexed by tier number; the entry 0 is unused. */
  readonly weaponRiseByTier: readonly number[];
  readonly magicRiseByTier: readonly number[];
  /** Indexed by tier number minus one. */
  readonly weaponRiseByLevel: readonly LevelTable[];
  readonly magicRiseByLevel: readonly LevelTable[];
  readonly excellent: ExcellentCurve;
  readonly physicalAttackDamageIncreaseCap: number;
  readonly setBonusPerLevel: number;
  readonly setBonusMinimumLevel: number;
  readonly defenseDisplayFactor: number;
}

/** Wings, jewelry and transformation rings only carry the level. */
export interface Requirements {
  readonly level: number;
  readonly strength?: number;
  readonly agility?: number;
  readonly energy?: number;
  readonly vitality?: number;
  readonly leadership?: number;
}

interface BaseItem {
  /** `<group>-<number>`, unique. Names are not: the Lucky pieces repeat them. */
  readonly id: string;
  readonly group: number;
  readonly number: number;
  readonly name: string;
  readonly groupName: string;
  readonly dropLevel: number;
  readonly tier: number;
  readonly tierLabel: string;
  readonly width: number;
  readonly height: number;
  readonly slot: number;
  readonly durability: number;
  readonly weaponType: string;
  readonly hands: number;
  readonly requirements: Requirements;
  readonly classes: readonly ClassKey[];
  readonly masterOnly: boolean;
  readonly family: string | null;
  readonly dropsFromMonsters: boolean;
  readonly source: string;
  readonly sockets: number;
}

interface DefensiveItem extends BaseItem {
  readonly defense: number;
  readonly defenseRate: number;
  readonly attackSpeed: number;
  readonly walkSpeed: number;
}

export interface WeaponItem extends BaseItem {
  readonly kind: 'weapon';
  readonly minDamage: number;
  readonly maxDamage: number;
  readonly attackSpeed: number;
  readonly magicPower: number;
  readonly riseKind: RiseKind;
  readonly riseBase: number;
  readonly magicRiseBase: number;
  readonly scepterRise: number;
  readonly weaponKindSkill: number;
  readonly noWeaponFlag: boolean;
  readonly dualWield: boolean;
}

export interface ArmorItem extends DefensiveItem {
  readonly kind: 'armor';
}

export interface ShieldItem extends DefensiveItem {
  readonly kind: 'shield';
}

export interface GlovesItem extends DefensiveItem {
  readonly kind: 'gloves';
}

export interface BootsItem extends DefensiveItem {
  readonly kind: 'boots';
}

export interface WingItem extends BaseItem {
  readonly kind: 'wing';
  readonly defense: number;
  readonly damageIncrease: number;
  readonly damageAbsorb: number;
}

export interface RingItem extends BaseItem {
  readonly kind: 'ring';
}

export interface PendantItem extends BaseItem {
  readonly kind: 'pendant';
}

/** Orbs, crystals and scrolls. */
export interface OrbItem extends BaseItem {
  readonly kind: 'orb';
}

export interface TransformationItem extends BaseItem {
  readonly kind: 'transformation';
  readonly skin: string;
  readonly effects: readonly string[];
}

export type WikiItem =
  | WeaponItem
  | ArmorItem
  | ShieldItem
  | GlovesItem
  | BootsItem
  | WingItem
  | RingItem
  | PendantItem
  | OrbItem
  | TransformationItem;

export type ItemKind = WikiItem['kind'];

export interface ItemSet {
  readonly number: number;
  readonly name: string;
  readonly pieceCount: number;
  /** Item ids. */
  readonly pieces: readonly string[];
  readonly tier: number;
  readonly tierLabel: string;
  readonly maximumDropLevel: number;
  readonly classes: readonly ClassKey[];
  readonly is380: boolean;
}

export interface AncientSetPiece {
  readonly number: number;
  /** Name of the item group in the server, for example `Armor` or `Misc1`. */
  readonly group: string;
  readonly bonusAttribute: string;
  readonly discriminator: number;
}

export interface AncientSet {
  readonly name: string;
  readonly options: readonly string[];
  readonly items: readonly AncientSetPiece[];
}

export interface WikiData {
  readonly generatedAt: string;
  readonly source: string;
  readonly tables: WikiTables;
  readonly tierLabels: readonly string[];
  readonly classKeys: readonly ClassKey[];
  readonly items: readonly WikiItem[];
  readonly sets: readonly ItemSet[];
  readonly ancientSets: readonly AncientSet[];
}
