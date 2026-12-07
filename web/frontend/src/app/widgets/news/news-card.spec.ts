import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { buildNewsSummary } from '../../../testing/factories';
import { NewsCard } from './news-card';
import { NewsCardSkeleton } from './news-card-skeleton';

async function show(attributes = '', overrides: Parameters<typeof buildNewsSummary>[0] = {}) {
  const view = await render(`<mu-news-card [article]="article" ${attributes} />`, {
    imports: [NewsCard],
    providers: [provideRouter([])],
    componentProperties: { article: buildNewsSummary(overrides) },
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  return { ...view, navigate };
}

const NAME = 'Anunciamos la gran apertura';

describe('NewsCard', () => {
  it('shows cover, category, title, date and excerpt, and links to the note', async () => {
    const { container, navigate } = await show();
    const link = screen.getByRole('link', { name: NAME });

    fireEvent.click(link);

    expect(link.getAttribute('href')).toBe('/noticias/anunciamos-la-gran-apertura');
    expect(navigate).toHaveBeenCalledWith('/noticias/anunciamos-la-gran-apertura');
    expect(screen.getByRole('heading', { level: 3, name: NAME })).toBeTruthy();
    expect(screen.getByText('Novedades')).toBeTruthy();
    expect(screen.getByRole('img', { name: 'La elfa de MU Dynasty frente a la tormenta' })).toBe(
      container.querySelector('img'),
    );
    expect(container.querySelector('img')?.getAttribute('loading')).toBe('lazy');
    const date = screen.getByText('1 de diciembre de 2026');
    expect(date.getAttribute('datetime')).toBe('2026-12-01T15:00:00Z');
    expect(screen.getByText(/Te contamos qué vas a encontrar/)).toBeTruthy();
  });

  it('fetches the cover of the featured variant first', async () => {
    const { container } = await show('variant="featured"');

    expect(container.querySelector('img')?.getAttribute('fetchpriority')).toBe('high');
    expect(container.querySelector('mu-news-card')?.getAttribute('data-variant')).toBe('featured');
    expect(screen.getByText(/Te contamos qué vas a encontrar/)).toBeTruthy();
  });

  it('keeps only category, title and date in the compact variant', async () => {
    const { container } = await show('variant="compact"');

    expect(container.querySelector('mu-news-cover')).toBeNull();
    expect(screen.queryByText(/Te contamos qué vas a encontrar/)).toBeNull();
    expect(screen.getByText('Novedades')).toBeTruthy();
    expect(screen.getByText('1 de diciembre de 2026')).toBeTruthy();
  });

  it('keeps the frame of the cover with an ornament when there is none', async () => {
    const { container } = await show('', { cover: null });

    expect(screen.queryByRole('img')).toBeNull();
    expect(container.querySelector('mu-news-cover mu-ornament')).not.toBeNull();
  });

  it('takes the level of its heading', async () => {
    await show('[headingLevel]="2"');

    expect(screen.getByRole('heading', { level: 2, name: NAME })).toBeTruthy();
  });
});

describe('NewsCardSkeleton', () => {
  it.each([
    ['', 3, 3],
    ['count="6"', 6, 6],
    ['variant="featured" count="1"', 1, 1],
    ['variant="compact" count="2"', 2, 0],
  ])('draws %s as %i cards with %i covers', async (attributes, cards, covers) => {
    const { container } = await render(`<mu-news-card-skeleton ${attributes} />`, {
      imports: [NewsCardSkeleton],
    });

    expect(container.querySelectorAll('.card')).toHaveLength(cards);
    expect(container.querySelectorAll('.cover')).toHaveLength(covers);
  });
});
