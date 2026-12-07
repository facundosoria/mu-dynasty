import type { ClassKey, ItemSet, WikiItem } from '@data-access/wiki';
import { setOfItem } from './set-bonus';

export type CatalogFlag = 'level380' | 'master' | 'sockets' | 'noDrop';

export interface CatalogFilters {
  /** Part of the name; case and surrounding spaces do not matter. */
  readonly query: string;
  /** Items of any of these classes. */
  readonly classes: readonly ClassKey[];
  /** Items of any of these `weaponType` values. */
  readonly types: readonly string[];
  /** Items that satisfy every one of these. */
  readonly flags: readonly CatalogFlag[];
}

export type Grouping = 'tier' | 'class' | 'type' | 'family' | 'set' | 'group' | 'none';

export interface ItemGroup {
  /** The heading of the group as the old wiki writes it; the groups are sorted by it. */
  readonly key: string;
  /** The tier number when grouping by tier, otherwise null. */
  readonly tier: number | null;
  readonly items: readonly WikiItem[];
}

/** The keys of the groups that gather what has no value to be grouped by. */
export const GROUP_KEYS = {
  noClass: 'Sin clase',
  noFamily: 'Sin familia',
  noSet: 'Fuera de set',
  all: 'Todos',
} as const;

const FLAG_FILTERS: Readonly<Record<CatalogFlag, (item: WikiItem) => boolean>> = {
  level380: (item) => item.requirements.level >= 380,
  master: (item) => item.masterOnly,
  sockets: (item) => item.sockets > 0,
  noDrop: (item) => !item.dropsFromMonsters,
};

/** The item types of the catalog, sorted. */
export function catalogTypes(items: readonly WikiItem[]): string[] {
  return [...new Set(items.map((item) => item.weaponType))].sort();
}

export function filterItems(items: readonly WikiItem[], filters: CatalogFilters): WikiItem[] {
  const query = filters.query.toLowerCase().trim();
  const { classes, types, flags } = filters;
  return items.filter(
    (item) =>
      item.name.toLowerCase().includes(query) &&
      (classes.length === 0 || item.classes.some((c) => classes.includes(c))) &&
      (types.length === 0 || types.includes(item.weaponType)) &&
      flags.every((flag) => FLAG_FILTERS[flag](item)),
  );
}

function groupKey(grouping: Grouping, sets: readonly ItemSet[]): (item: WikiItem) => string {
  const keys: Readonly<Record<Grouping, (item: WikiItem) => string>> = {
    tier: (item) => `Tier ${String(item.tier)}`,
    class: (item) => item.classes.map((c) => c.toUpperCase()).join(' / ') || GROUP_KEYS.noClass,
    type: (item) => item.weaponType,
    family: (item) => item.family ?? GROUP_KEYS.noFamily,
    set: (item) => {
      const set = setOfItem(sets, item.id);
      return set ? `Set ${set.name}` : GROUP_KEYS.noSet;
    },
    group: (item) => item.groupName,
    none: () => GROUP_KEYS.all,
  };
  return keys[grouping];
}

/**
 * The items in groups: tiers by number, the rest by name in Spanish, and inside each group by
 * drop level, keeping the order of the catalog between equals.
 */
export function groupItems(
  items: readonly WikiItem[],
  grouping: Grouping,
  sets: readonly ItemSet[],
): ItemGroup[] {
  const keyOf = groupKey(grouping, sets);
  const members = new Map<string, WikiItem[]>();
  for (const item of items) {
    const key = keyOf(item);
    const group = members.get(key);
    if (group) group.push(item);
    else members.set(key, [item]);
  }

  const groups = Array.from(members, ([key, group]): ItemGroup => ({
    key,
    tier: grouping === 'tier' ? (group[0]?.tier ?? null) : null,
    items: group.sort((a, b) => a.dropLevel - b.dropLevel),
  }));
  return groups.sort((a, b) =>
    a.tier !== null && b.tier !== null ? a.tier - b.tier : a.key.localeCompare(b.key, 'es'),
  );
}
