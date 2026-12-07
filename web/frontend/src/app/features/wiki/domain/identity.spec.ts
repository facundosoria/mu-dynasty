/** Configurations, icons, slugs and the links of the ancient sets. */
import { describe, expect, it } from 'vitest';
import { ITEM_GROUP_NUMBERS, resolveAncientPieces } from './ancient';
import { glowFor, iconPath } from './icons';
import { nextOption, toggleAncient, toggleExcellent } from './item-options';
import { DATA, ITEMS_BY_ID, itemById, setNamed } from './real-data.testing';
import { BASE_CONFIG, clampLevel, normalizeConfig } from './simulation';
import { ancientSlug, itemIdFromSlug, itemSlug, setNumberFromSlug, setSlug } from './slugs';

const { items, sets, ancientSets } = DATA;
const config = ([excellent, ancient]: readonly [boolean, boolean]) => ({
  ...BASE_CONFIG,
  excellent,
  ancient,
});

describe('item options', () => {
  it.each([
    // before, after toggling excellent, after toggling ancient
    [
      [false, false],
      [true, false],
      [true, true],
    ],
    [
      [true, false],
      [false, false],
      [true, true],
    ],
    [
      [true, true],
      [false, false],
      [true, false],
    ],
    [
      [false, true],
      [true, true],
      [false, false],
    ],
  ] as const)('toggles %o', (before, excellent, ancient) => {
    const start = { ...config(before), level: 7, option: 2 };

    expect(toggleExcellent(start)).toEqual({
      ...start,
      ...config(excellent),
      level: 7,
      option: 2,
    });
    expect(toggleAncient(start)).toEqual({ ...start, ...config(ancient), level: 7, option: 2 });
  });

  it('rotates the option from 0 to 4', () => {
    const options = [0, 1, 2, 3, 4].map((option) => nextOption({ ...BASE_CONFIG, option }).option);

    expect(options).toEqual([1, 2, 3, 4, 0]);
  });
});

describe('simulation', () => {
  it.each([
    [-1, 0],
    [0, 0],
    [7.9, 7],
    [15, 15],
    [16, 15],
    [Number.POSITIVE_INFINITY, 15],
    [Number.NaN, 0],
  ])('clamps the level %s to %i', (level, expected) => {
    expect(clampLevel(level)).toBe(expected);
  });

  it('completes and corrects a configuration', () => {
    expect(normalizeConfig({})).toEqual(BASE_CONFIG);
    expect(normalizeConfig({ level: 99, option: 9, ancient: true })).toEqual({
      level: 15,
      excellent: true,
      ancient: true,
      option: 4,
    });
    expect(normalizeConfig({ excellent: true, option: -3 })).toEqual(config([true, false]));
    expect(normalizeConfig({ level: 3, option: 2 })).toMatchObject({ level: 3, option: 2 });
  });
});

describe('icons', () => {
  it.each([
    [0, 0],
    [2, 0],
    [3, 3],
    [6, 5],
    [15, 15],
  ])('shows at +%i the glow %i', (level, glow) => {
    expect(glowFor(level)).toBe(glow);
  });

  it('names the icon by item, glow and quality', () => {
    const armor = itemById('8-1');

    expect(iconPath(armor, BASE_CONFIG)).toBe('/img/items/item_8_1_0.png');
    expect(iconPath(armor, { ...config([true, false]), level: 6 })).toBe(
      '/img/items/item_8_1_5_e.png',
    );
    expect(iconPath(armor, { ...config([true, true]), level: 15 })).toBe(
      '/img/items/item_8_1_15_a.png',
    );
    expect(iconPath(itemById('12-7'), BASE_CONFIG)).toBe('/img/items/item_12_7_0.png');
  });
});

describe('slugs', () => {
  it('builds them from the name and the identity', () => {
    expect(itemSlug(itemById('8-1'))).toBe('dragon-armor-8-1');
    expect(setSlug(setNamed('Dragon'))).toBe('dragon-1');
    expect(ancientSets.slice(0, 1).map(ancientSlug)).toEqual(['warrior']);
  });

  it('goes there and back for every item and set', () => {
    expect(items.map((item) => itemIdFromSlug(itemSlug(item)))).toEqual(
      items.map((item) => item.id),
    );
    expect(sets.map((set) => setNumberFromSlug(setSlug(set)))).toEqual(
      sets.map((set) => set.number),
    );
  });

  it('is unique for the 602 items, 68 sets and 38 ancient sets', () => {
    expect(new Set(items.map(itemSlug)).size).toBe(602);
    expect(new Set(sets.map(setSlug)).size).toBe(68);
    expect(new Set(ancientSets.map(ancientSlug)).size).toBe(38);
    expect(ancientSets.map(ancientSlug).every((slug) => /^[a-z0-9-]+$/.test(slug))).toBe(true);
  });

  it('resolves by the identity at the end, whatever the words say', () => {
    expect(itemIdFromSlug('wrong-name-8-1')).toBe('8-1');
    expect(itemIdFromSlug('8-1')).toBe('8-1');
    expect(itemIdFromSlug('potion-2-13-15')).toBe('13-15');
    expect(setNumberFromSlug('wrong-name-12')).toBe(12);
    expect(setNumberFromSlug('0')).toBe(0);
  });

  it.each(['', 'dragon-armor', 'dragon-armor-8', 'dragon-8-1-armor', 'dragon8-1'])(
    'finds no item in %o',
    (slug) => {
      expect(itemIdFromSlug(slug)).toBeNull();
    },
  );

  it.each(['', 'dragon', 'dragon-1-x', 'dragon1'])('finds no set in %o', (slug) => {
    expect(setNumberFromSlug(slug)).toBeNull();
  });
});

describe('resolveAncientPieces', () => {
  it('links every piece of the 38 sets with its item', () => {
    const pieces = ancientSets.flatMap((set) => resolveAncientPieces(set, ITEMS_BY_ID));
    const unlinked = pieces.filter((piece) => piece.item === null);

    expect(ancientSets).toHaveLength(38);
    expect(pieces).toHaveLength(157);
    expect(unlinked).toEqual([]);
    for (const { group, number, item } of pieces) {
      expect(item?.id).toBe(`${String(ITEM_GROUP_NUMBERS[group])}-${String(number)}`);
    }
  });

  it('keeps the data of the piece', () => {
    const [warrior] = ancientSets;
    if (!warrior) throw new Error('No ancient sets');

    expect(resolveAncientPieces(warrior, ITEMS_BY_ID)[0]).toEqual({
      ...warrior.items[0],
      item: itemById('11-5'),
    });
  });

  it('leaves without a link what the catalog does not have', () => {
    const piece = { bonusAttribute: 'TotalVitality', discriminator: 1 };
    const unknown = {
      name: 'Unknown',
      options: [],
      items: [
        { ...piece, group: 'Armor', number: 999 },
        { ...piece, group: 'Nowhere', number: 1 },
      ],
    };

    const resolved = resolveAncientPieces(unknown, ITEMS_BY_ID);

    expect(resolved.map((entry) => entry.item)).toEqual([null, null]);
  });

  it('numbers the groups as the server does', () => {
    expect(Object.values(ITEM_GROUP_NUMBERS)).toEqual(Array.from({ length: 16 }, (_, i) => i));
    expect(ITEM_GROUP_NUMBERS['Scepters']).toBe(2);
    expect(ITEM_GROUP_NUMBERS['Misc1']).toBe(13);
  });
});
