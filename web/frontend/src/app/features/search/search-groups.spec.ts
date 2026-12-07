import {
  MAX_PER_GROUP,
  MAX_RECENT,
  QUICK_ACCESSES,
  listGroups,
  readRecent,
  remember,
} from './search-groups';
import type { SearchType } from './search-documents';
import type { SearchHit } from './search-index.service';
import { buildHit } from './search.testing';

const many = (type: SearchType): SearchHit[] =>
  Array.from({ length: 8 }, (_, index) => buildHit(type, `${type} ${String(index)}`));

const answered = (hits: readonly SearchHit[]) =>
  listGroups({ query: 'x', answered: true, hits, recent: [] });

describe('listGroups', () => {
  it('groups by kind, in a fixed order, keeping the order of the score', () => {
    const groups = answered([
      buildHit('page', 'Descargas'),
      buildHit('ancient', 'Warrior'),
      buildHit('news', 'Nota'),
      buildHit('set', 'Dragon'),
      buildHit('item', 'Sword'),
    ]);

    expect(groups.map((group) => group.title)).toEqual(['Items', 'Sets', 'Noticias', 'Páginas']);
    expect(groups[1]?.options.map(({ hit }) => hit.title)).toEqual(['Warrior', 'Dragon']);
  });

  it('stops at five of each kind and twenty in all, numbered across the groups', () => {
    const groups = answered([...many('item'), ...many('set'), ...many('news'), ...many('page')]);
    const options = groups.flatMap((group) => group.options);

    expect(groups.map((group) => group.options.length)).toEqual(Array(4).fill(MAX_PER_GROUP));
    expect(options.map((option) => option.position)).toEqual([...Array(20).keys()]);
  });

  it('offers the quick accesses and the recent results before anything is typed', () => {
    const groups = listGroups({
      query: '  ',
      answered: false,
      hits: [],
      recent: [buildHit('item', 'Sword')],
    });

    expect(groups.map((group) => group.title)).toEqual(['Accesos rápidos', 'Recientes']);
    expect(groups[0]?.options.map(({ hit }) => hit.url)).toEqual([
      '/descargas',
      '/registro',
      '/wiki',
      '/ranking',
    ]);
  });

  it('offers the quick accesses when nothing is found, and nothing while it is not known', () => {
    expect(answered([]).map((group) => group.key)).toEqual(['quick']);
    expect(listGroups({ query: 'x', answered: false, hits: [], recent: [] })).toEqual([]);
  });
});

describe('recent results', () => {
  it('keeps the newest first, without repeats, five at most', () => {
    const chosen = many('item').reduce<SearchHit[]>((recent, next) => remember(recent, next), []);

    const again = remember(chosen, { ...buildHit('item', 'item 5'), terms: ['item'] });

    expect(again).toHaveLength(MAX_RECENT);
    expect(again.map((hit) => hit.title)).toEqual([
      'item 5',
      'item 7',
      'item 6',
      'item 4',
      'item 3',
    ]);
    expect(again[0]?.terms).toEqual([]);
  });

  it('keeps the icon of an item only when it is whole', () => {
    const stored = { ...buildHit('item', 'Sword'), icon: '/img/items/item_0_0_0.png' };
    const whole = { ...stored, cells: { width: 1, height: 3 } };

    expect(readRecent([whole])[0]).toMatchObject({ icon: whole.icon, cells: whole.cells });
    for (const cells of [undefined, { width: '1', height: 3 }]) {
      expect(readRecent([{ ...stored, cells }])[0]).not.toHaveProperty('icon');
    }
  });

  it('drops whatever was stored and is not a result of the site', () => {
    const good = QUICK_ACCESSES[0];

    expect(readRecent('x')).toEqual([]);
    expect(
      readRecent([
        null,
        3,
        { id: 'a' },
        { ...good, url: 'https://example.com' },
        { ...good, type: 'other' },
        good,
      ]),
    ).toEqual([good]);
    expect(readRecent(many('item'))).toHaveLength(MAX_RECENT);
  });
});
