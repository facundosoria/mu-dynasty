import { TestBed } from '@angular/core/testing';
import { Clock } from '@core';
import { screen, within } from '@testing-library/angular';
import {
  buildCharacterRankingPage,
  buildGuildRankEntry,
  buildGuildRankingPage,
  buildPkRankEntry,
  buildPkRankingPage,
} from '../../../testing/factories';
import { settle, showRanking } from './ranking.testing';

const rows = (name: string) =>
  within(screen.getByRole('table', { name })).getAllByRole('row').slice(1);
const cells = (row: HTMLElement) =>
  [...row.children].map((cell) => cell.textContent.replace(/\s+/g, ' ').trim());
const headers = (name: string) =>
  within(screen.getByRole('table', { name }))
    .getAllByRole('columnheader')
    .map((cell) => cell.textContent.replace(/#/g, '').trim());
const tab = (name: string) => screen.getByRole('tab', { name });

describe('RankingPage', () => {
  it('opens the tab and the page of its address, asking only for it', async () => {
    const { answer, http } = await showRanking('/ranking?vista=guilds&pagina=2');

    const params = await answer(
      '/api/ranking/guilds',
      buildGuildRankingPage({
        page: 2,
        totalPages: 3,
        totalItems: 130,
        items: [
          buildGuildRankEntry({ rank: 51 }),
          buildGuildRankEntry({ rank: 52, name: 'Alba', master: null }),
        ],
      }),
    );

    expect(params).toEqual({ page: '2', size: '50' });
    expect(screen.getByRole('heading', { level: 1, name: 'Ranking' })).toBeTruthy();
    expect(tab('Guilds').getAttribute('aria-selected')).toBe('true');
    expect(
      screen.getByText('El puntaje es la suma de nivel + nivel master de los miembros.'),
    ).toBeTruthy();
    expect(headers('Ranking de guilds')).toEqual([
      'Puesto',
      'Escudo',
      'Guild',
      'Maestro',
      'Miembros',
      'Puntaje',
    ]);
    expect(rows('Ranking de guilds').map(cells)).toEqual([
      ['51', '', 'Umbra', 'Aldara', '24', '11.840'],
      ['52', '', 'Alba', '—', '24', '11.840'],
    ]);
    http.verify();
  });

  it('asks for each tab when it is opened, from its first page', async () => {
    const { answer, press, location, http } = await showRanking('/ranking?pagina=3');
    await answer('/api/ranking/characters', buildCharacterRankingPage({ page: 3, totalPages: 5 }));

    await press(tab('PK / Héroes'));
    const killers = await answer('/api/ranking/pk', buildPkRankingPage());

    expect(killers).toEqual({ kind: 'killers', page: '1', size: '50' });
    expect(location()).toBe('/ranking?vista=pk');
    expect(headers('Ranking de asesinos')).toEqual([
      'Puesto',
      'Personaje',
      'Clase',
      'Guild',
      'Muertes',
      'Estado',
    ]);
    expect(rows('Ranking de asesinos').map(cells)).toEqual([
      ['1', 'Morgath', 'Duel Master', '—Sin guild', '37', 'Asesino buscado'],
    ]);

    await press(screen.getByRole('button', { name: 'Héroes' }));
    const heroes = await answer(
      '/api/ranking/pk',
      buildPkRankingPage({
        items: [buildPkRankEntry({ name: 'Aldara', kills: 0, state: 'hero' })],
      }),
    );

    expect(heroes).toMatchObject({ kind: 'heroes' });
    expect(location()).toBe('/ranking?vista=pk&tipo=heroes');
    expect(headers('Ranking de héroes')).toEqual([
      'Puesto',
      'Personaje',
      'Clase',
      'Guild',
      'Estado',
    ]);
    expect(rows('Ranking de héroes').map(cells)[0]?.at(-1)).toBe('Héroe');
    http.verify();
  });

  it.each([
    ['/ranking?vista=guilds', '/api/ranking/guilds', 'Todavía no hay guilds en el ranking'],
    ['/ranking?vista=pk', '/api/ranking/pk', 'Todavía no hay asesinos'],
    ['/ranking?vista=pk&tipo=heroes', '/api/ranking/pk', 'Todavía no hay héroes'],
  ])('has its own words for nobody in %s', async (url, path, title) => {
    const { answer } = await showRanking(url);

    await answer(path, buildGuildRankingPage({ items: [], totalItems: 0, totalPages: 0 }));

    expect(screen.getByText(title)).toBeTruthy();
  });

  it('says how old the ranking is, by the clock of the application', async () => {
    TestBed.overrideProvider(Clock, {
      useValue: { now: () => Date.parse('2027-01-20T02:13:00Z') },
    });
    const { answer } = await showRanking('/ranking?vista=guilds');

    await answer(
      '/api/ranking/guilds',
      buildGuildRankingPage({ updatedAt: '2027-01-20T02:10:00Z' }),
    );
    await settle();

    expect(screen.getByText('Actualizado', { exact: false }).textContent.trim()).toBe(
      'Actualizado hace 3 min',
    );
  });
});
