import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fireEvent, screen, within } from '@testing-library/angular';
import { computeStats, levelTable, BASE_CONFIG, type StatKey } from '../domain';
import { DATA, itemById } from '../domain/real-data.testing';
import { openWiki } from '../wiki.testing';
import { calculationRules } from './calculation';
import { itemDescription } from './item-description';
import { levelTableText } from './level-rows';
import { comparatorLevel } from './set-panel';
import { STAT_LABELS, statText } from './stat-labels';

const { tables, items } = DATA;
const DRAGON = '/wiki/items/dragon-armor-8-1';

const heading = (): HTMLElement => screen.getByRole('heading', { level: 1 });
const button = (name: string | RegExp): HTMLElement => screen.getByRole('button', { name });
const slider = (): HTMLElement => screen.getByRole('slider', { name: 'Nivel del item' });
const levels = (): HTMLElement => screen.getByRole('region', { name: 'Tabla de niveles' });
const meta = (selector: string): string | null | undefined => {
  const element = TestBed.inject(DOCUMENT).head.querySelector(selector);
  return element?.getAttribute(selector.startsWith('link') ? 'href' : 'content');
};

describe('stat labels', () => {
  it('has a text for every stat any item shows', () => {
    const shown = new Set<StatKey>(
      items.flatMap((item) => computeStats(tables, item, BASE_CONFIG).map((row) => row.key)),
    );

    expect(shown.size).toBe(Object.keys(STAT_LABELS).length);
    for (const key of shown) expect(STAT_LABELS[key]).toBeTruthy();
  });

  it('writes the difference with +0, with its suffix and sign', () => {
    const row = { key: 'weaponRise', value: 12.5, accent: true, highlight: true, suffix: '%' };

    expect(statText({ ...row, delta: 2.34 } as never)).toEqual({
      key: 'weaponRise',
      label: 'Rise de arma',
      value: '12,5%',
      delta: '+2,3%',
      emphasis: 'highlight',
    });
    expect(statText({ ...row, suffix: null, highlight: false, delta: -4 } as never)).toMatchObject({
      value: '12,5',
      delta: '-4',
      emphasis: 'accent',
    });
    expect(
      statText({ ...row, accent: false, highlight: false, delta: null } as never),
    ).toMatchObject({ delta: null, emphasis: null });
  });
});

describe('item description', () => {
  it.each([
    [
      '8-1',
      'Dragon Armor: armadura de tier 3 para Dark Knight y Magic Gladiator. Defensa 37 a +0. Mirá sus valores de +0 a +15.',
    ],
    ['0-3', /^Katache: espada 1 mano de tier 1 para .+\. Daño \d+–\d+ a \+0\./],
    ['13-8', /^.+: anillo de tier 1 .*Durabilidad \d+ a \+0\./],
  ])('describes the item %s', (id, expected) => {
    expect(itemDescription(tables, itemById(id))).toMatch(expected);
  });

  it('lists the requirements of an orb, without a promise of levels', () => {
    const orb = items.find((item) => item.kind === 'orb');
    if (!orb) throw new Error('No orb');

    const text = itemDescription(tables, orb);

    expect(text).toContain('Requisitos:');
    expect(text).not.toContain('+15');
  });
});

describe('level rows', () => {
  it('names the columns after the kind of the rows', () => {
    const columns = (id: string): readonly string[] =>
      levelTableText(levelTable(tables, itemById(id), BASE_CONFIG)).columns;

    expect(columns('0-3')).toEqual(['Daño mín.', 'Daño máx.', 'Rise']);
    expect(columns('8-1')).toEqual(['Defensa', 'Mostrada', 'Rise']);
    expect(columns('5-21')).toEqual(['Rise']);
    expect(columns('13-8')).toEqual([]);
  });
});

describe('calculation', () => {
  it('explains weapons, armors and the rest in their own words, without file names', () => {
    const rules = (id: string): string => calculationRules(tables, itemById(id)).join(' ');

    expect(rules('0-3')).toContain('El daño es el daño base');
    expect(rules('8-1')).toContain('de ×1,05 a ×1,30');
    expect(rules('13-8')).toMatch(/^Excellent suma/);
    expect(rules('0-3') + rules('8-1')).not.toContain('.cs');
  });
});

describe('comparatorLevel', () => {
  it('never opens the comparator under +10', () => {
    expect(comparatorLevel(tables, 3)).toBe(10);
    expect(comparatorLevel(tables, 13)).toBe(13);
  });
});

describe('item page', () => {
  it('shows the item at +0 and describes the page', async () => {
    await openWiki(DRAGON);

    expect(heading().textContent).toContain('Dragon Armor');
    expect(screen.getByText('Dark Knight · Magic Gladiator')).toBeTruthy();
    expect(within(levels()).getAllByRole('row')).toHaveLength(17);
    expect(TestBed.inject(DOCUMENT).title).toBe('Dragon Armor · MU Dynasty');
    expect(meta('meta[name="description"]')).toContain('Defensa 37 a +0');
    expect(meta('link[rel="canonical"]')).toContain(DRAGON);
  });

  it('opens the configuration an address describes', async () => {
    await openWiki(`${DRAGON}?nivel=11&anc=true&op=3`);

    expect(slider()).toHaveProperty('value', '11');
    expect(button('Ancient').getAttribute('aria-pressed')).toBe('true');
    expect(button('Excellent').getAttribute('aria-pressed')).toBe('true');
    expect(button('Opción +3')).toBeTruthy();
    expect(heading().getAttribute('data-quality')).toBe('ancient');
  });

  it('writes every choice in the address, with the rules of the domain', async () => {
    const wiki = await openWiki(DRAGON);
    const query = (): Record<string, string> =>
      Object.fromEntries(new URLSearchParams(wiki.address().split('?')[1]));

    fireEvent.input(slider(), { target: { value: '7' } });
    fireEvent.click(button('Ancient'));
    fireEvent.click(button('Opción +0'));
    await wiki.settle();
    expect(query()).toEqual({ nivel: '7', exc: 'true', anc: 'true', op: '1' });

    fireEvent.click(button('Excellent'));
    await wiki.settle();
    expect(query()).toEqual({ nivel: '7', op: '1' });
    expect(heading().getAttribute('data-quality')).toBeNull();

    fireEvent.click(button('Excellent'));
    await wiki.settle();
    expect(query()).toEqual({ nivel: '7', op: '1', exc: 'true' });
    expect(heading().getAttribute('data-quality')).toBe('excellent');
    expect(TestBed.inject(DOCUMENT).title).toBe('Dragon Armor · MU Dynasty');
    expect(meta('link[rel="canonical"]')).toMatch(/dragon-armor-8-1$/);
  });

  it('moves the level with the arrows, within its limits, and with a row of the table', async () => {
    const wiki = await openWiki(DRAGON);
    const body = TestBed.inject(DOCUMENT).body;

    fireEvent.keyDown(body, { key: 'ArrowLeft' });
    fireEvent.keyDown(body, { key: 'ArrowRight' });
    fireEvent.keyDown(body, { key: 'ArrowRight' });
    // The slider has its own arrows.
    fireEvent.keyDown(slider(), { key: 'ArrowRight' });
    await wiki.settle();
    expect(wiki.address()).toContain('nivel=2');

    fireEvent.click(within(levels()).getByRole('button', { name: '+15' }));
    await wiki.settle();
    expect(wiki.address()).toContain('nivel=15');
    expect(within(levels()).getByRole('button', { name: '+15' }).getAttribute('aria-current')).toBe(
      'true',
    );
    fireEvent.keyDown(body, { key: 'ArrowRight' });
    await wiki.settle();
    expect(wiki.address()).toContain('nivel=15');
  });

  it('links the set comparator at the level of the item, +10 at least', async () => {
    const wiki = await openWiki(`${DRAGON}?nivel=3`);
    const link = (): string | null =>
      screen.getByRole('link', { name: 'Comparar el set' }).getAttribute('href');

    expect(link()).toBe('/wiki/sets/dragon-1?nivel=10');
    await wiki.go(`${DRAGON}?nivel=13`);
    expect(link()).toBe('/wiki/sets/dragon-1?nivel=13');
  });

  it('draws neither table nor chart for an item with nothing that grows', async () => {
    await openWiki('/wiki/items/ring-of-ice-13-8');

    expect(screen.queryByRole('region', { name: 'Tabla de niveles' })).toBeNull();
    expect(screen.queryByRole('img', { name: /de \+0 a \+15/ })).toBeNull();
    expect(slider()).toBeTruthy();
    expect(screen.getByText('Este item no pertenece a un set de armadura.')).toBeTruthy();
  });

  it('shows only the requirements of an orb, without a simulator', async () => {
    const orb = items.find((item) => item.kind === 'orb');
    if (!orb) throw new Error('No orb');

    await openWiki(`/wiki/items/${orb.id}`);

    expect(screen.getByRole('heading', { name: 'Requisitos para aprender la skill' })).toBeTruthy();
    expect(screen.queryByRole('slider')).toBeNull();
    expect(screen.queryByText('Cómo se calcula')).toBeNull();
  });

  it('shows the fixed effects of a transformation ring and the warning of a mace', async () => {
    const wiki = await openWiki('/wiki/items/transformation-ring-13-10');

    expect(screen.getByRole('heading', { name: 'Efectos fijos' })).toBeTruthy();
    expect(screen.getByText('Desde +3 requiere nivel 50')).toBeTruthy();

    await wiki.go('/wiki/items/chaos-dragon-axe-2-6');
    expect(screen.getByText(/no le asigna flag de maza ni de cetro/)).toBeTruthy();
  });

  it('moves to the canonical slug, keeping the query', async () => {
    const wiki = await openWiki('/wiki/items/otro-nombre-8-1?nivel=4');

    expect(wiki.address()).toBe(`${DRAGON}?nivel=4`);
  });

  it.each(['/wiki/items/nada-99-99', '/wiki/items/sin-numero'])(
    'answers 404 to %s',
    async (url) => {
      const wiki = await openWiki(url);

      expect(heading().textContent).toContain('Item no encontrado');
      expect(wiki.response.status).toBe(404);
    },
  );
});
