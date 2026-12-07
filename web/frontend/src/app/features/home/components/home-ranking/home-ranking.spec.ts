import { screen } from '@testing-library/angular';
import { buildCharacterRankingPage, buildGuildRankingPage } from '../../../../../testing/factories';
import { renderBlock } from '../home-block.testing';
import { HomeRanking } from './home-ranking';

const CHARACTERS = '/api/ranking/characters';
const GUILDS = '/api/ranking/guilds';

describe('HomeRanking', () => {
  it('asks for five characters and three guilds, each in its column', async () => {
    const { answer } = await renderBlock(HomeRanking);

    expect(await answer(CHARACTERS, buildCharacterRankingPage())).toEqual({
      page: '1',
      size: '5',
    });
    expect(await answer(GUILDS, buildGuildRankingPage())).toEqual({ page: '1', size: '3' });

    expect(screen.getByRole('heading', { level: 2, name: 'Ranking' })).toBeTruthy();
    const columns = screen.getAllByRole('heading', { level: 3 });
    expect(columns.map((title) => title.textContent.trim())).toEqual(['Personajes', 'Guilds']);
    expect(screen.getByText('Aldara')).toBeTruthy();
    expect(screen.getByText('Umbra')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Ver ranking' }).getAttribute('href')).toBe('/ranking');
  });

  it('keeps the rows of each column while they are on their way', async () => {
    const { container } = await renderBlock(HomeRanking);

    expect(container.querySelectorAll('mu-ranking-list-skeleton .row')).toHaveLength(8);
  });

  it('says in each column that it has nobody yet', async () => {
    const { answer } = await renderBlock(HomeRanking);

    await answer(CHARACTERS, buildCharacterRankingPage({ items: [] }));
    await answer(GUILDS, buildGuildRankingPage({ items: [] }));

    expect(screen.getByText('Todavía no hay personajes en el ranking')).toBeTruthy();
    expect(screen.getByText('Todavía no hay guilds')).toBeTruthy();
  });

  it('lets a column fail and be asked again without the other', async () => {
    const { answer, fail, http, settle } = await renderBlock(HomeRanking);

    await fail(CHARACTERS);
    await answer(GUILDS, buildGuildRankingPage());

    expect(screen.getByRole('alert').textContent).toContain('No pudimos cargar el ranking');
    expect(screen.getByText('Umbra')).toBeTruthy();

    screen.getByRole('button', { name: 'Reintentar' }).click();
    await settle();
    http.expectNone((request) => request.url === GUILDS);
    await answer(CHARACTERS, buildCharacterRankingPage());

    expect(screen.queryByRole('alert')).toBeNull();
    expect(screen.getByText('Aldara')).toBeTruthy();
  });
});
