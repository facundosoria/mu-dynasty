import {
  CLASS_KEYS,
  RISE_KINDS,
  type AncientSet,
  type AncientSetPiece,
  type ItemKind,
  type ItemSet,
  type Requirements,
  type WikiData,
  type WikiItem,
  type WikiTables,
} from './wiki-data';

/** Throws when the value at `path` does not have the expected shape. */
type Check = (value: unknown, path: string) => void;

/** One check per property, so a property added to a type cannot be left unchecked. */
type Shape<T> = { readonly [K in keyof T]-?: Check };

/** The levels from +0 to +15. */
const LEVELS = 16;

function fail(path: string, expected: string): never {
  throw new Error(`Invalid wiki data: ${path} must be ${expected}`);
}

const text: Check = (value, path) => {
  if (typeof value !== 'string') fail(path, 'a string');
};

const numeric: Check = (value, path) => {
  if (typeof value !== 'number' || !Number.isFinite(value)) fail(path, 'a number');
};

const flag: Check = (value, path) => {
  if (typeof value !== 'boolean') fail(path, 'a boolean');
};

function oneOf(allowed: readonly string[]): Check {
  return (value, path) => {
    if (typeof value !== 'string' || !allowed.includes(value)) {
      fail(path, `one of ${allowed.join(', ')} (got ${JSON.stringify(value)})`);
    }
  };
}

function nullable(check: Check): Check {
  return (value, path) => {
    if (value !== null) check(value, path);
  };
}

function optional(check: Check): Check {
  return (value, path) => {
    if (value !== undefined) check(value, path);
  };
}

function list(check: Check, minimum = 0): Check {
  return (value, path) => {
    if (!Array.isArray(value)) fail(path, 'an array');
    if (value.length < minimum) fail(path, `an array of at least ${String(minimum)} entries`);
    value.forEach((entry, index) => {
      check(entry, `${path}[${String(index)}]`);
    });
  };
}

function members(value: unknown, path: string): Readonly<Record<string, unknown>> {
  if (typeof value !== 'object' || value === null || Array.isArray(value)) fail(path, 'an object');
  return value as Readonly<Record<string, unknown>>;
}

function object<T>(shape: Shape<T>): Check {
  const checks = Object.entries<Check>(shape);
  return (value, path) => {
    const record = members(value, path);
    for (const [key, check] of checks) check(record[key], `${path}.${key}`);
  };
}

const levels = list(numeric, LEVELS);
const classes = list(oneOf(CLASS_KEYS));

const tables = object<WikiTables>({
  maximumItemLevel: numeric,
  damageIncreaseByLevel: levels,
  durabilityByLevel: levels,
  defenseIncreaseByLevel: levels,
  shieldDefenseByLevel: levels,
  wingDefenseByLevel: levels,
  wingDefenseByLevelThird: levels,
  staffRiseEven: levels,
  staffRiseOdd: levels,
  scepterRiseEven: levels,
  scepterRiseOdd: levels,
  tierMaximumDropLevel: list(numeric, 1),
  weaponRiseByTier: list(numeric, 1),
  magicRiseByTier: list(numeric, 1),
  weaponRiseByLevel: list(levels, 1),
  magicRiseByLevel: list(levels, 1),
  excellent: object<WikiTables['excellent']>({
    baseBonus: numeric,
    bonusPerRefinement: numeric,
    curveRatio: numeric,
  }),
  physicalAttackDamageIncreaseCap: numeric,
  setBonusPerLevel: numeric,
  setBonusMinimumLevel: numeric,
  defenseDisplayFactor: numeric,
});

const requirements = object<Requirements>({
  level: numeric,
  strength: optional(numeric),
  agility: optional(numeric),
  energy: optional(numeric),
  vitality: optional(numeric),
  leadership: optional(numeric),
});

type OfKind<K extends ItemKind> = Extract<WikiItem, { kind: K }>;
type CommonItem = Omit<OfKind<'ring'>, 'kind'>;
/** What a kind adds to the properties every item has. */
type Extra<K extends ItemKind> = Omit<OfKind<K>, keyof CommonItem | 'kind'>;

const commonItem = object<CommonItem>({
  id: text,
  group: numeric,
  number: numeric,
  name: text,
  groupName: text,
  dropLevel: numeric,
  tier: numeric,
  tierLabel: text,
  width: numeric,
  height: numeric,
  slot: numeric,
  durability: numeric,
  weaponType: text,
  hands: numeric,
  requirements,
  classes,
  masterOnly: flag,
  family: nullable(text),
  dropsFromMonsters: flag,
  source: text,
  sockets: numeric,
});

const defensive = object<Extra<'armor'>>({
  defense: numeric,
  defenseRate: numeric,
  attackSpeed: numeric,
  walkSpeed: numeric,
});

/** Jewelry and orbs add nothing to the common properties. */
const nothing: Check = () => undefined;

const EXTRA_BY_KIND: Readonly<Record<ItemKind, Check>> = {
  weapon: object<Extra<'weapon'>>({
    minDamage: numeric,
    maxDamage: numeric,
    attackSpeed: numeric,
    magicPower: numeric,
    riseKind: oneOf(RISE_KINDS),
    riseBase: numeric,
    magicRiseBase: numeric,
    scepterRise: numeric,
    weaponKindSkill: numeric,
    noWeaponFlag: flag,
    dualWield: flag,
  }),
  armor: defensive,
  shield: defensive,
  gloves: defensive,
  boots: defensive,
  wing: object<Extra<'wing'>>({ defense: numeric, damageIncrease: numeric, damageAbsorb: numeric }),
  ring: nothing,
  pendant: nothing,
  orb: nothing,
  transformation: object<Extra<'transformation'>>({ skin: text, effects: list(text) }),
};

const kind = oneOf(Object.keys(EXTRA_BY_KIND));

const item: Check = (value, path) => {
  const declared = members(value, path)['kind'];
  kind(declared, `${path}.kind`);
  commonItem(value, path);
  EXTRA_BY_KIND[declared as ItemKind](value, path);
};

const data = object<WikiData>({
  generatedAt: text,
  source: text,
  tables,
  tierLabels: list(text, 1),
  classKeys: classes,
  items: list(item, 1),
  sets: list(
    object<ItemSet>({
      number: numeric,
      name: text,
      pieceCount: numeric,
      pieces: list(text),
      tier: numeric,
      tierLabel: text,
      maximumDropLevel: numeric,
      classes,
      is380: flag,
    }),
  ),
  ancientSets: list(
    object<AncientSet>({
      name: text,
      options: list(text),
      items: list(
        object<AncientSetPiece>({
          number: numeric,
          group: text,
          bonusAttribute: text,
          discriminator: numeric,
        }),
      ),
    }),
  ),
});

/** The parsed JSON as wiki data. It throws an error that names the first thing that is wrong. */
export function parseWikiData(json: unknown): WikiData {
  data(json, 'data');
  return json as WikiData;
}
