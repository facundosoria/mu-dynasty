import { describe, expect, it } from 'vitest';
import {
  GROUP_KEYS,
  catalogTypes,
  filterItems,
  groupItems,
  type CatalogFilters,
  type ItemGroup,
} from './catalog';
import { DATA, itemById } from './real-data.testing';

const { items, sets } = DATA;
const NONE: CatalogFilters = { query: '', classes: [], types: [], flags: [] };
const filtered = (filters: Partial<CatalogFilters>) => filterItems(items, { ...NONE, ...filters });
const keys = (groups: readonly ItemGroup[]) => groups.map((group) => group.key);
const ids = (group: readonly { id: string }[]) => group.map((item) => item.id);

describe('filterItems', () => {
  it('keeps everything without filters', () => {
    expect(filtered({})).toEqual(items);
  });

  it('searches in the name without minding case or surrounding spaces', () => {
    const found = filtered({ query: '  DRAGON arm ' });

    expect(found.map((item) => item.name)).toContain('Dragon Armor');
    expect(found.every((item) => item.name.toLowerCase().includes('dragon arm'))).toBe(true);
    expect(filtered({ query: 'no such item' })).toEqual([]);
  });

  it.each([
    ['level380', 53],
    ['master', 7],
    ['sockets', 51],
    ['noDrop', 111],
  ] as const)('applies the flag %s', (flag, count) => {
    const found = filtered({ flags: [flag] });

    expect(found).toHaveLength(count);
    expect(
      found.every(
        {
          level380: (item: (typeof found)[number]) => item.requirements.level >= 380,
          master: (item: (typeof found)[number]) => item.masterOnly,
          sockets: (item: (typeof found)[number]) => item.sockets > 0,
          noDrop: (item: (typeof found)[number]) => !item.dropsFromMonsters,
        }[flag],
      ),
    ).toBe(true);
  });

  it('takes level 380 as 380 or more', () => {
    const [kris] = items;
    if (!kris) throw new Error('Empty catalog');
    const at = (level: number) => ({ ...kris, requirements: { level } });

    const found = filterItems([at(379), at(380), at(400)], { ...NONE, flags: ['level380'] });

    expect(found.map((item) => item.requirements.level)).toEqual([380, 400]);
  });

  it('requires every flag', () => {
    const found = filtered({ flags: ['sockets', 'noDrop'] });

    expect(found).toEqual(items.filter((item) => item.sockets > 0 && !item.dropsFromMonsters));
  });

  it('joins several classes', () => {
    const found = filtered({ classes: ['elf', 'sum'] });

    expect(found).toEqual(
      items.filter((item) => item.classes.includes('elf') || item.classes.includes('sum')),
    );
    expect(found.length).toBeGreaterThan(filtered({ classes: ['elf'] }).length);
  });

  it('joins several types', () => {
    const found = filtered({ types: ['Arco', 'Ballesta'] });

    expect(new Set(found.map((item) => item.weaponType))).toEqual(new Set(['Arco', 'Ballesta']));
  });

  it('combines the filters', () => {
    const found = filtered({ query: 'dragon', classes: ['dk'], types: ['Armadura'] });

    expect(found.map((item) => item.name)).toContain('Dragon Armor');
    expect(found).toEqual(
      items.filter(
        (item) =>
          item.name.toLowerCase().includes('dragon') &&
          item.classes.includes('dk') &&
          item.weaponType === 'Armadura',
      ),
    );
  });
});

describe('catalogTypes', () => {
  it('lists each type once, sorted', () => {
    const types = catalogTypes(items);

    expect(types).toHaveLength(24);
    expect(types).toEqual([...new Set(types)].sort());
    expect(types[0]).toBe('Alas');
  });
});

describe('groupItems', () => {
  it('groups by tier in numeric order', () => {
    const [first] = items;
    if (!first) throw new Error('Empty catalog');
    const tiers = [10, 2, 1].map((tier) => ({ ...first, id: String(tier), tier }));

    const groups = groupItems(tiers, 'tier', []);

    expect(keys(groups)).toEqual(['Tier 1', 'Tier 2', 'Tier 10']);
    expect(groups.map((group) => group.tier)).toEqual([1, 2, 10]);
    expect(groupItems(items, 'tier', sets).map((group) => group.tier)).toEqual([
      1, 2, 3, 4, 5, 6, 7,
    ]);
  });

  it.each([
    ['class', 'DW / DK / ELF / MG / DL / SUM / RF'],
    ['type', 'Armadura'],
    ['family', 'Lucky'],
    ['set', 'Set Dragon'],
    ['group', 'Armaduras'],
  ] as const)('groups by %s in Spanish alphabetical order', (grouping, expected) => {
    const groups = groupItems(items, grouping, sets);

    expect(keys(groups)).toContain(expected);
    expect(keys(groups)).toEqual([...keys(groups)].sort((a, b) => a.localeCompare(b, 'es')));
    expect(groups.every((group) => group.tier === null)).toBe(true);
    expect(groups.flatMap((group) => group.items)).toHaveLength(items.length);
  });

  it('sorts the names as Spanish does, not by code point', () => {
    const [first] = items;
    if (!first) throw new Error('Empty catalog');
    const named = ['Zeta', 'Ñandú', 'nube', 'Árbol'].map((groupName) => ({ ...first, groupName }));

    expect(keys(groupItems(named, 'group', []))).toEqual(['Árbol', 'nube', 'Ñandú', 'Zeta']);
  });

  it('puts everything in one group', () => {
    const [group, ...others] = groupItems(items, 'none', sets);

    expect(others).toEqual([]);
    expect(group?.key).toBe(GROUP_KEYS.all);
    expect(group?.items).toHaveLength(items.length);
  });

  it('gathers what has no class, family or set', () => {
    const kris = itemById('0-0');
    const orphan = { ...kris, classes: [] };

    expect(keys(groupItems([orphan], 'class', sets))).toEqual([GROUP_KEYS.noClass]);
    expect(keys(groupItems([kris], 'family', sets))).toEqual([GROUP_KEYS.noFamily]);
    expect(keys(groupItems([kris], 'set', sets))).toEqual([GROUP_KEYS.noSet]);
  });

  it('orders each group by drop level, keeping the catalog order between equals', () => {
    const kris = itemById('0-0');
    const shuffled = [
      { ...kris, id: 'c', dropLevel: 9 },
      { ...kris, id: 'a', dropLevel: 3 },
      { ...kris, id: 'b', dropLevel: 3 },
    ];

    const [group] = groupItems(shuffled, 'none', []);

    expect(ids(group?.items ?? [])).toEqual(['a', 'b', 'c']);
    expect(ids(shuffled)).toEqual(['c', 'a', 'b']);
  });

  it('gives no groups for no items', () => {
    expect(groupItems([], 'tier', sets)).toEqual([]);
  });
});
