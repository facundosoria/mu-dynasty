/** The comparator, the ancient sets, the refinement curve and the frame around them. */
import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fireEvent, screen, within } from '@testing-library/angular';
import { compareSet, refinementCurve } from './domain';
import { DATA, ITEMS_BY_ID, setNamed } from './domain/real-data.testing';
import { limitedSlugs, itemPrerenderParams, setPrerenderParams } from './prerender-params';
import { dropRange } from './refinement/refinement-view';
import { chosenSet } from './sets/set-comparator.store';
import { setOption } from './sets/set-view';
import { pathOfOldHash } from './shared/wiki-paths';
import { openWiki } from './wiki.testing';
import { WIKI_DATA_LOADER } from '@data-access/wiki';
import { readWikiJson } from './domain/real-data.testing';

const { tables, sets } = DATA;
const dragon = setNamed('Dragon');
const heading = (): string => screen.getByRole('heading', { level: 1 }).textContent.trim();
const level = (): HTMLElement => screen.getByRole('slider', { name: 'Nivel del set' });

describe('old addresses', () => {
  it.each([
    ['/cat', '/wiki'],
    ['/item', '/wiki'],
    ['/sets', '/wiki/sets'],
    ['/anc', '/wiki/ancient'],
    ['/curve', '/wiki/refinamiento'],
  ])('moves the hash #%s to %s', (fragment, path) => {
    expect(pathOfOldHash(fragment)).toBe(path);
  });

  it('leaves any other fragment alone', () => {
    expect(pathOfOldHash(null)).toBeNull();
    expect(pathOfOldHash('contenido')).toBeNull();
  });

  it('goes from the old hash to the new screen when the wiki starts', async () => {
    const wiki = await openWiki('/wiki#/anc');

    expect(wiki.address()).toBe('/wiki/ancient');
    expect(heading()).toBe('Ancient sets');
  });
});

describe('prerender params', () => {
  const load = {
    provide: WIKI_DATA_LOADER,
    useValue: { load: () => Promise.resolve(readWikiJson()) },
  };

  it('names every item and every set', async () => {
    TestBed.configureTestingModule({ providers: [load] });

    const items = await TestBed.runInInjectionContext(() => itemPrerenderParams(undefined));
    const pages = await TestBed.runInInjectionContext(() => setPrerenderParams(''));

    expect(items).toHaveLength(602);
    expect(pages).toHaveLength(68);
    expect(items).toContainEqual({ slug: 'dragon-armor-8-1' });
    expect(pages).toContainEqual({ slug: 'dragon-1' });
  });

  it('cuts the list for a quick build', () => {
    expect(limitedSlugs(['a', 'b', 'c'], '2')).toEqual([{ slug: 'a' }, { slug: 'b' }]);
    expect(limitedSlugs(['a'], '0')).toEqual([]);
    expect(limitedSlugs(['a'], 'todo')).toEqual([{ slug: 'a' }]);
  });
});

describe('set comparator', () => {
  it('chooses the set of the slug, or Dragon without one', () => {
    expect(chosenSet(sets, null)).toBe(dragon);
    expect(chosenSet(sets, 'bronze-0')?.name).toBe('Bronze');
    expect(chosenSet(sets, 'nada-999')).toBeNull();
    expect(chosenSet([], null)).toBeNull();
    expect(setOption(dragon)).toBe('T3 · Dragon (5 piezas) · DK MG');
  });

  it('compares the Dragon set at +10 by default', async () => {
    await openWiki('/wiki/sets');
    const comparison = compareSet(tables, dragon, ITEMS_BY_ID, 10);

    expect(heading()).toBe('Comparador de sets');
    expect(level()).toHaveProperty('value', '10');
    expect(screen.getByText(`+${String(comparison.bonusDefense)} de defensa (+5%).`)).toBeTruthy();
    const bonus = screen.getByRole('region', { name: 'Bonus por nivel' });
    expect(within(bonus).getAllByRole('row')).toHaveLength(7);
    expect(screen.getByRole('img', { name: /Defensa de \+0 a \+15: piezas sueltas/ })).toBeTruthy();
  });

  it('writes the level and the set in the address', async () => {
    const wiki = await openWiki('/wiki/sets');

    fireEvent.input(level(), { target: { value: '9' } });
    await wiki.settle();
    expect(wiki.address()).toBe('/wiki/sets?nivel=9');
    expect(screen.getByText('Sin bonus: necesita +10.')).toBeTruthy();

    fireEvent.change(screen.getByRole('combobox', { name: 'Set' }), { target: { value: '0' } });
    await wiki.settle();
    expect(wiki.address()).toBe('/wiki/sets/bronze-0?nivel=9');
    expect(heading()).toBe('Set Bronze');
    expect(TestBed.inject(DOCUMENT).title).toBe('Set Bronze · MU Dynasty');
  });

  it('moves to the canonical slug and answers 404 to a set that does not exist', async () => {
    const wiki = await openWiki('/wiki/sets/otro-1?nivel=12');
    expect(wiki.address()).toBe('/wiki/sets/dragon-1?nivel=12');

    await wiki.go('/wiki/sets/nada-999');
    expect(heading()).toBe('Set no encontrado');
    expect(wiki.response.status).toBe(404);
  });
});

describe('ancient sets', () => {
  it('lists each set with its pieces linked and its options by pieces', async () => {
    await openWiki('/wiki/ancient');
    const [first] = DATA.ancientSets;
    if (!first) throw new Error('No ancient set');

    expect(screen.getAllByRole('heading', { level: 2 })).toHaveLength(38);
    const card = screen.getByRole('heading', { level: 2, name: first.name }).closest('li');
    if (!card) throw new Error('No card');
    const links = within(card).getAllByRole('link');
    expect(links).toHaveLength(first.items.length);
    expect(links[0]?.getAttribute('href')).toMatch(/^\/wiki\/items\/\d+-\d+$/);
    expect(card.textContent).toContain('2 piezas');
    expect(card.querySelectorAll('.options .is-key')).toHaveLength(3);
  });

  it('follows the link of a piece to its card, at the canonical slug', async () => {
    const wiki = await openWiki('/wiki/ancient');

    const [boots] = screen.getAllByRole('link', { name: /Boots/ });
    if (!boots) throw new Error('No boots');
    fireEvent.click(boots);
    await wiki.settle();

    expect(wiki.address()).toMatch(/^\/wiki\/items\/[a-z-]+-11-\d+$/);
  });
});

describe('refinement curve', () => {
  it('writes the limits of the drop levels', () => {
    const tiers = refinementCurve(tables, DATA.tierLabels).tiers;

    expect(dropRange(tiers[0] as never)).toBe(`0 – ${String(tables.tierMaximumDropLevel[0])}`);
    expect(dropRange(tiers[6] as never)).toBe(`${String(tiers[6]?.minimumDropLevel)}+`);
  });

  it('draws the seven tiers, told apart by stroke and marker, with their tables', async () => {
    await openWiki('/wiki/refinamiento');

    const chart = screen.getByRole('img', { name: /Rise físico total por tier/ });
    const lines = [...chart.querySelectorAll('polyline')];
    expect(lines).toHaveLength(7);
    expect(new Set(lines.map((line) => line.getAttribute('stroke-dasharray'))).size).toBe(7);
    const markers = [...chart.querySelectorAll('g.series')].map((group) =>
      group.querySelector('path')?.getAttribute('d'),
    );
    expect(new Set(markers).size).toBe(7);
    const tiers = screen.getByRole('region', { name: 'Rise por tier' });
    expect(within(tiers).getAllByRole('row')).toHaveLength(8);
    expect(screen.getByRole('region', { name: 'Factor de excellent' }).textContent).toContain(
      '75%',
    );
  });
});

describe('frame of the wiki', () => {
  it('marks the section being read', async () => {
    const wiki = await openWiki('/wiki/sets/dragon-1');
    const current = (): string[] => {
      const nav = screen.getByRole('navigation', { name: 'Secciones de la wiki' });
      return within(nav)
        .getAllByRole('link')
        .filter((link) => link.getAttribute('aria-current') === 'page')
        .map((link) => link.textContent.trim());
    };

    expect(current()).toEqual(['Sets']);
    await wiki.go('/wiki?clase=dk');
    expect(current()).toEqual(['Catálogo']);
  });
});
