import { render, screen, within } from '@testing-library/angular';
import { places } from '../../ranking.testing';
import { RankingPodium } from './ranking-podium';

const cards = () => within(screen.getByRole('list', { name: 'Podio' })).getAllByRole('listitem');

describe('RankingPodium', () => {
  it('shows the three places in their order, with class, levels and guild', async () => {
    await render(RankingPodium, { inputs: { entries: places(1, 3) } });

    expect(screen.getAllByRole('heading', { level: 2 }).map((h) => h.textContent.trim())).toEqual([
      'Heroe1',
      'Heroe2',
      'Heroe3',
    ]);
    const [first] = cards();
    for (const text of ['Puesto 1', 'High Elf', 'Nivel 400 · Master 212', 'Umbra']) {
      expect(first?.textContent).toContain(text);
    }
    expect(cards().some((card) => card.hasAttribute('aria-current'))).toBe(false);
  });

  it('points at the searched one', async () => {
    await render(RankingPodium, { inputs: { entries: places(1, 3), highlight: 'Heroe2' } });

    expect(cards().map((card) => card.getAttribute('aria-current'))).toEqual([null, 'true', null]);
  });
});
