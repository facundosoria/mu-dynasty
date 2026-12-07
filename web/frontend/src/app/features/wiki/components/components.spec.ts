import { signal } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { render, screen } from '@testing-library/angular';
import { DATA, itemById } from '../domain/real-data.testing';
import { ItemCard, mainFact } from './item-card/item-card';
import { CHART, chartGeometry, polylinePoints, xOfLevel } from './line-chart/chart-geometry';
import { LineChart } from './line-chart/line-chart';
import { SERIES_STYLES, seriesStyle } from './line-chart/series-styles';
import { WikiScreen } from './wiki-screen/wiki-screen';

const { tables, items } = DATA;
const rising = Array.from({ length: 16 }, (_, level) => level * 10);

describe('chart geometry', () => {
  it('spreads the sixteen levels between the margins', () => {
    expect(xOfLevel(0)).toBe(16);
    expect(xOfLevel(15)).toBe(544);
  });

  it('puts a known series on a scale from zero, with room over the highest value', () => {
    const { lines, grid } = chartGeometry([rising, rising.map(() => 0)]);
    const [first, flat] = lines;

    // The top of the scale is 150 × 1.08 = 162, over 200 − 2 × 16 = 168 of height.
    expect(first?.[0]).toEqual({ x: 16, y: 184 });
    expect(first?.[15]?.y).toBeCloseTo(184 - (150 / 162) * 168, 6);
    expect(first?.[3]?.y).toBeCloseTo(184 - (30 / 162) * 168, 6);
    expect(flat?.every((point) => point.y === CHART.height - CHART.padding)).toBe(true);
    expect(grid).toEqual([16, 58, 100, 142, 184]);
  });

  it('writes the points of a polyline', () => {
    expect(
      polylinePoints([
        { x: 1, y: 2.345 },
        { x: 3, y: 4 },
      ]),
    ).toBe('1.00,2.35 3.00,4.00');
  });

  it('has a stroke and a marker of its own for each of seven series', () => {
    expect(new Set(SERIES_STYLES.map((style) => style.marker)).size).toBe(7);
    expect(new Set(SERIES_STYLES.map((style) => style.dashes)).size).toBe(7);
    expect(seriesStyle(7)).toBe(SERIES_STYLES[0]);
  });
});

describe('LineChart', () => {
  const series = [{ name: 'Defensa', values: rising }];

  it('draws each series, names the chart and points out the level', async () => {
    const { container } = await render(LineChart, {
      inputs: { series, label: 'Defensa de 0 a 150', mark: 15 },
    });

    expect(screen.getByRole('img', { name: 'Defensa de 0 a 150' })).toBeTruthy();
    expect(container.querySelector('polyline')?.getAttribute('points')).toMatch(/^16\.00,184\.00 /);
    expect(container.querySelectorAll('g.series path')).toHaveLength(16);
    expect(container.querySelector('.mark-point')?.getAttribute('cx')).toBe('544');
    expect(screen.queryByRole('table')).toBeNull();
    expect(screen.queryByRole('list')).toBeNull();
  });

  it('can add a legend and the values as a table', async () => {
    const { container } = await render(LineChart, {
      inputs: { series, label: 'Defensa', legend: true, table: true },
    });

    expect(screen.getByRole('list').textContent).toContain('Defensa');
    expect(screen.getAllByRole('row')).toHaveLength(17);
    expect(screen.getByRole('row', { name: '+15 150' })).toBeTruthy();
    expect(container.querySelector('.mark-point')).toBeNull();
  });
});

describe('ItemCard', () => {
  it.each([
    ['0-3', /^Daño \d+–\d+$/],
    ['8-1', /^Defensa 37$/],
    ['13-8', /^Durabilidad \d+$/],
  ])('shows the main fact of %s', (id, fact) => {
    expect(mainFact(itemById(id))).toMatch(fact);
  });

  it('shows the requirements as the fact of an orb', () => {
    const orb = items.find((item) => item.kind === 'orb');
    if (!orb) throw new Error('No orb');

    expect(mainFact(orb)).toMatch(/(Energía|Nivel|Fuerza|Agilidad|Comando) |Sin requisitos/);
  });

  it('is one link to the card of the item, with its facts', async () => {
    const { container } = await render(ItemCard, {
      inputs: { item: itemById('8-1'), tables },
    });

    const link = screen.getByRole('link', { name: 'Dragon Armor' });
    expect(link.getAttribute('href')).toBe('/wiki/items/dragon-armor-8-1');
    expect(container.textContent).toContain('Tier 3');
    expect(container.textContent).toContain('Nivel de drop 59');
    expect(container.textContent).toContain('DK MG');
    expect(container.querySelector('img')?.getAttribute('src')).toBe('/img/items/item_8_1_0.png');
    expect(container.textContent).not.toContain('Rise');
  });

  it('marks master items, sockets and the rise of a weapon', async () => {
    const master = items.find((candidate) => candidate.masterOnly);
    const socketed = items.find((candidate) => candidate.sockets > 0);
    if (!master || !socketed) throw new Error('No master or socketed item');

    const first = await render(ItemCard, { inputs: { item: master, tables } });
    expect(first.container.textContent).toContain('Master');
    first.fixture.componentRef.setInput('item', socketed);
    first.fixture.detectChanges();
    expect(first.container.textContent).toContain('sockets');
    first.fixture.componentRef.setInput('item', itemById('0-3'));
    first.fixture.detectChanges();
    expect(first.container.textContent).toMatch(/Rise \+\d/);
  });
});

describe('WikiScreen', () => {
  it('leaves what is not hydrated without replay while the load has failed', async () => {
    const viewState = signal<{ status: string }>({ status: 'loading' });
    const ensureLoaded = vi.fn(() => Promise.resolve());
    const { fixture } = await render(
      '<mu-wiki-screen><h1 ngb="d0" jsaction="click:;">Dragon Armor</h1></mu-wiki-screen>',
      {
        imports: [WikiScreen],
        providers: [{ provide: WikiDataStore, useValue: { viewState, ensureLoaded } }],
      },
    );
    const card = screen.getByRole('heading', { name: 'Dragon Armor' });
    expect(card.hasAttribute('jsaction')).toBe(true);

    viewState.set({ status: 'error' });
    fixture.detectChanges();

    expect(card.hasAttribute('jsaction')).toBe(false);
    expect(card.getAttribute('ngb')).toBe('d0');
    expect(screen.getByRole('alert').textContent).toContain('No pudimos cargar la wiki');
    screen.getByRole('button', { name: 'Reintentar' }).click();
    expect(ensureLoaded).toHaveBeenCalledTimes(1);
  });
});
