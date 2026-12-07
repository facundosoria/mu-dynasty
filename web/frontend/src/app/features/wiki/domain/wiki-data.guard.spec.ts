import { parseWikiData } from '@data-access/wiki';
import { describe, expect, it } from 'vitest';
import { DATA, readWikiJson } from './real-data.testing';

type Json = Record<string, unknown>;

/** The real data with the value at a path replaced; `undefined` removes the property. */
function broken(path: readonly (string | number)[], value: unknown): unknown {
  const json = readWikiJson() as Json;
  const parent = path.slice(0, -1).reduce<Json>((node, key) => node[key] as Json, json);
  const last = String(path.at(-1));
  if (value === undefined) Reflect.deleteProperty(parent, last);
  else parent[last] = value;
  return json;
}

const indexOfKind = (kind: string): number => DATA.items.findIndex((item) => item.kind === kind);

describe('parseWikiData', () => {
  it('accepts the real data and returns it as it came', () => {
    const json = readWikiJson();

    expect(parseWikiData(json)).toBe(json);
    expect(DATA.items).toHaveLength(602);
    expect(DATA.sets).toHaveLength(68);
    expect(DATA.ancientSets).toHaveLength(38);
    expect(DATA.tierLabels).toHaveLength(7);
    expect(DATA.classKeys).toEqual(['dw', 'dk', 'elf', 'mg', 'dl', 'sum', 'rf']);
  });

  it.each<[string, (string | number)[], unknown, string]>([
    ['an item without id', ['items', 3, 'id'], undefined, 'data.items[3].id must be a string'],
    [
      'an unknown kind',
      ['items', 0, 'kind'],
      'pet',
      'data.items[0].kind must be one of weapon, armor, shield, gloves, boots, wing, ring, pendant, orb, transformation (got "pet")',
    ],
    ['no tables', ['tables'], undefined, 'data.tables must be an object'],
    [
      'a short level table',
      ['tables', 'durabilityByLevel'],
      [0, 1],
      'data.tables.durabilityByLevel must be an array of at least 16 entries',
    ],
    [
      'a short rise row',
      ['tables', 'weaponRiseByLevel', 2],
      [0],
      'data.tables.weaponRiseByLevel[2] must be an array of at least 16 entries',
    ],
    [
      'a number as text',
      ['tables', 'excellent', 'curveRatio'],
      '1.22',
      'data.tables.excellent.curveRatio must be a number',
    ],
    [
      'a number that is not finite',
      ['tables', 'setBonusPerLevel'],
      Number.NaN,
      'data.tables.setBonusPerLevel must be a number',
    ],
    ['an empty catalog', ['items'], [], 'data.items must be an array of at least 1 entries'],
    ['sets that are not a list', ['sets'], {}, 'data.sets must be an array'],
    ['an item that is a list', ['items', 0], [], 'data.items[0] must be an object'],
    ['a null item', ['items', 0], null, 'data.items[0] must be an object'],
    [
      'an unknown class',
      ['items', 0, 'classes', 0],
      'xx',
      'data.items[0].classes[0] must be one of dw, dk, elf, mg, dl, sum, rf (got "xx")',
    ],
    ['a flag as text', ['sets', 0, 'is380'], 'no', 'data.sets[0].is380 must be a boolean'],
    [
      'a family that is a number',
      ['items', 0, 'family'],
      1,
      'data.items[0].family must be a string',
    ],
    [
      'an optional requirement with a wrong type',
      ['items', 0, 'requirements', 'strength'],
      '40',
      'data.items[0].requirements.strength must be a number',
    ],
    [
      'no required level',
      ['items', 0, 'requirements', 'level'],
      undefined,
      'data.items[0].requirements.level must be a number',
    ],
    [
      'a weapon with an unknown rise',
      ['items', 0, 'riseKind'],
      'both',
      'data.items[0].riseKind must be one of weapon, magic, none (got "both")',
    ],
    [
      'an ancient piece without group',
      ['ancientSets', 1, 'items', 0, 'group'],
      undefined,
      'data.ancientSets[1].items[0].group must be a string',
    ],
  ])('rejects %s', (_case, path, value, message) => {
    expect(() => parseWikiData(broken(path, value))).toThrow(`Invalid wiki data: ${message}`);
  });

  it.each([
    ['weapon', 'minDamage'],
    ['armor', 'walkSpeed'],
    ['shield', 'defenseRate'],
    ['gloves', 'defense'],
    ['boots', 'attackSpeed'],
    ['wing', 'damageAbsorb'],
    ['transformation', 'effects'],
  ])('rejects a %s without %s', (kind, property) => {
    const index = indexOfKind(kind);

    expect(() => parseWikiData(broken(['items', index, property], undefined))).toThrow(
      `data.items[${String(index)}].${property}`,
    );
  });

  it.each([null, 'data', 7, []])('rejects %o instead of the data', (json) => {
    expect(() => parseWikiData(json)).toThrow('Invalid wiki data: data must be an object');
  });
});
