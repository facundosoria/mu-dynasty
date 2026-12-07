import { TestBed } from '@angular/core/testing';
import { DOCUMENT } from '@angular/core';
import { fireEvent, screen, within } from '@testing-library/angular';
import { filterItems, groupItems } from '../domain';
import { DATA } from '../domain/real-data.testing';
import { openWiki } from '../wiki.testing';
import { listCodec, toggled } from './list-codec';

const { items, sets } = DATA;
const status = (): string => screen.getByRole('status').textContent.trim();
const chip = (name: string): HTMLElement => {
  const side = screen.getByRole('complementary', { name: 'Filtros' });
  return within(side).getByRole('button', { name });
};
const count = (classes: readonly 'dk'[]): number =>
  filterItems(items, { query: '', classes, types: [], flags: [] }).length;

describe('listCodec', () => {
  const classes = listCodec(['dw', 'dk', 'elf']);

  it('keeps only the allowed values, in their order', () => {
    expect(classes.parse('elf,zz,dw')).toEqual(['dw', 'elf']);
    expect(classes.parse(null)).toEqual([]);
  });

  it('takes any value once when there is no list of them', () => {
    expect(listCodec().parse('Arco,Libro,Arco,')).toEqual(['Arco', 'Libro']);
  });

  it('leaves an empty list out of the address', () => {
    expect(classes.serialize([])).toBeNull();
    expect(classes.serialize(['dw', 'dk'])).toBe('dw,dk');
  });

  it('adds a value or takes it out', () => {
    expect(toggled(['a'], 'b')).toEqual(['a', 'b']);
    expect(toggled(['a', 'b'], 'a')).toEqual(['b']);
  });
});

describe('catalog', () => {
  it('lists every item, grouped by tier', async () => {
    await openWiki('/wiki');

    expect(screen.getByRole('heading', { level: 2, name: '602 items' })).toBeTruthy();
    expect(status()).toBe('Mostrando 602');
    const [first] = groupItems(items, 'tier', sets);
    expect(
      screen.getByRole('heading', { level: 3, name: `T1 · ${DATA.tierLabels[0] ?? ''}` }),
    ).toBeTruthy();
    expect(first?.items.length).toBeGreaterThan(0);
  });

  it('counts a group of one in singular', async () => {
    await openWiki('/wiki?q=great+dragon+armor');

    const group = screen.getByRole('region', { name: /^T6/ });
    expect(within(group).getByText('1 item')).toBeTruthy();
  });

  it('opens the view an address describes', async () => {
    await openWiki('/wiki?clase=dk&tipo=Armadura&grupo=none&q=dragon&filtro=sockets');

    const expected = filterItems(items, {
      query: 'dragon',
      classes: ['dk'],
      types: ['Armadura'],
      flags: ['sockets'],
    });
    expect(status()).toBe(`Mostrando ${String(expected.length)}`);
    expect(chip('Dark Knight').getAttribute('aria-pressed')).toBe('true');
    expect(chip('Armadura').getAttribute('aria-pressed')).toBe('true');
    expect(screen.getByRole('searchbox')).toHaveProperty('value', 'dragon');
    expect(screen.getByRole('combobox', { name: 'Agrupar por' })).toHaveProperty('value', 'none');
  });

  it('writes each filter and the grouping in the address', async () => {
    const wiki = await openWiki('/wiki');

    fireEvent.click(chip('Dark Knight'));
    fireEvent.click(chip('Armadura'));
    fireEvent.click(chip('Solo master'));
    fireEvent.change(screen.getByRole('combobox', { name: 'Agrupar por' }), {
      target: { value: 'class' },
    });
    await wiki.settle();

    const query = new URLSearchParams(wiki.address().split('?')[1]);
    expect(Object.fromEntries(query)).toEqual({
      clase: 'dk',
      tipo: 'Armadura',
      filtro: 'master',
      grupo: 'class',
    });

    fireEvent.click(chip('Dark Knight'));
    await wiki.settle();
    expect(wiki.address()).not.toContain('clase');
  });

  it('searches by name once the typing pauses', async () => {
    const wiki = await openWiki('/wiki');
    const box = screen.getByRole('searchbox');

    fireEvent.input(box, { target: { value: 'dragon armor' } });
    fireEvent.keyDown(box, { key: 'Enter' });
    await wiki.settle();

    expect(wiki.address()).toContain('q=dragon%20armor');
    expect(status()).not.toBe('Mostrando 602');
  });

  it('says what to do when nothing matches, and clears every filter', async () => {
    const wiki = await openWiki('/wiki?q=zzzz&clase=dk&grupo=set');

    expect(screen.getByText('Ningún item coincide con esos filtros')).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'Limpiar filtros' }));
    await wiki.settle();

    expect(wiki.address()).toBe('/wiki?grupo=set');
    expect(status()).toBe('Mostrando 602');
  });

  it('counts the filters on the button that opens them, and clears them from the panel', async () => {
    const wiki = await openWiki('/wiki?clase=dk&q=a');

    fireEvent.click(screen.getByText('Filtros (2)'));
    await wiki.settle();
    const drawer = screen.getByRole('dialog', { name: 'Filtros' });
    fireEvent.click(within(drawer).getByRole('button', { name: 'Limpiar' }));
    await wiki.settle();

    expect(wiki.address()).toBe('/wiki');
    expect(count([])).toBe(602);
  });

  it('gives the search the focus with the slash, unless a field has it', async () => {
    const wiki = await openWiki('/wiki');
    const page = TestBed.inject(DOCUMENT);
    const box = screen.getByRole('searchbox');

    fireEvent.keyDown(screen.getByRole('combobox'), { key: '/' });
    expect(page.activeElement).not.toBe(box);
    fireEvent.keyDown(page.body, { key: '/' });
    await wiki.settle();

    expect(page.activeElement).toBe(box);
  });

  it('shows the error of a load that failed, and loads again on request', async () => {
    let attempts = 0;
    const wiki = await openWiki('/wiki', () => {
      attempts += 1;
      return Promise.resolve(attempts === 1 ? {} : DATA);
    });

    expect(screen.getByRole('alert').textContent).toContain('No pudimos cargar la wiki');
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));
    await wiki.settle();

    expect(status()).toBe('Mostrando 602');
  });
});
