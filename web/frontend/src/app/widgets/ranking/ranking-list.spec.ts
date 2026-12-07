import { render, screen, within } from '@testing-library/angular';
import { buildCharacterRankEntry, buildGuildRankEntry } from '../../../testing/factories';
import { RankingList } from './ranking-list';
import { RankingListSkeleton } from './ranking-list-skeleton';

const rows = () => within(screen.getByRole('list')).getAllByRole('listitem');
/** The parts of a row, one by one. */
const text = (row: HTMLElement) =>
  [...row.children].map((part) => part.textContent.replace(/\s+/g, ' ').trim()).join('|');

describe('RankingList', () => {
  it('numbers the characters with their class and levels', async () => {
    await render(RankingList, {
      inputs: {
        kind: 'characters',
        entries: [
          buildCharacterRankEntry(),
          buildCharacterRankEntry({ rank: 2, name: 'Korven', level: 388, masterLevel: 0 }),
        ],
      },
    });

    expect(rows().map(text)).toEqual([
      '1|High Elf|Aldara|Nivel 400 · Master 212',
      '2|High Elf|Korven|Nivel 388',
    ]);
  });

  it('numbers the guilds with their score', async () => {
    const { container } = await render(RankingList, {
      inputs: { kind: 'guilds', entries: [buildGuildRankEntry()] },
    });

    expect(rows().map(text)).toEqual(['1||Umbra|Puntaje 11.840']);
    expect(container.querySelector('mu-guild-logo')).toBeTruthy();
  });
});

describe('RankingListSkeleton', () => {
  it.each([
    [{}, 5],
    [{ count: 3 }, 3],
  ])('stands in for the rows that load: %o', async (inputs, count) => {
    const { container } = await render(RankingListSkeleton, { inputs });

    const host = container;
    expect(host.querySelectorAll('mu-skeleton')).toHaveLength(count);
    expect(host.getAttribute('aria-hidden')).toBe('true');
  });
});
