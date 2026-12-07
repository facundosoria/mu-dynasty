import { render, screen } from '@testing-library/angular';
import { NewsCategoryBadge } from './news-category';
import { NEWS_CATEGORY_LABELS } from './news-categories';

describe('NewsCategoryBadge', () => {
  it.each([
    ['novedades', 'Novedades', 'amethyst'],
    ['eventos', 'Eventos', 'rose'],
    ['mantenimiento', 'Mantenimiento', 'warning'],
    ['parches', 'Parches', 'neutral'],
  ] as const)('names %s «%s» in the %s tone', async (category, label, tone) => {
    await render(`<mu-news-category category="${category}" />`, { imports: [NewsCategoryBadge] });

    expect(screen.getByText(label).getAttribute('data-tone')).toBe(tone);
    expect(NEWS_CATEGORY_LABELS[category]).toBe(label);
  });
});
