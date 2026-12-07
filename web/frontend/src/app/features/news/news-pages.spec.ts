import { buildNewsPage, buildNewsSummary } from '../../../testing/factories';
import { appendPage, splitFeatured } from './news-pages';

const note = (slug: string, featured = false) => buildNewsSummary({ slug, featured });

describe('appendPage', () => {
  it('adds the notes of the page after the ones on screen', () => {
    const [one, two, three] = [note('uno'), note('dos'), note('tres')];

    expect(appendPage([one], buildNewsPage({ page: 2, items: [two, three] }))).toEqual([
      one,
      two,
      three,
    ]);
  });

  it('does not repeat a slug that moved to the next page', () => {
    const acc = [note('uno'), note('dos')];

    const after = appendPage(acc, buildNewsPage({ page: 2, items: [note('dos'), note('tres')] }));

    expect(after.map((item) => item.slug)).toEqual(['uno', 'dos', 'tres']);
  });

  it('keeps what there was when the page is empty, without changing it', () => {
    const acc = [note('uno')];

    expect(appendPage(acc, buildNewsPage({ items: [] }))).toEqual(acc);
    expect(appendPage(acc, buildNewsPage({ items: [] }))).not.toBe(acc);
  });
});

describe('splitFeatured', () => {
  it('takes the first featured note apart', () => {
    const items = [note('uno'), note('dos', true), note('tres', true)];

    const { featured, rest } = splitFeatured(items);

    expect(featured?.slug).toBe('dos');
    expect(rest.map((item) => item.slug)).toEqual(['uno', 'tres']);
  });

  it('has no featured note when none says so', () => {
    const items = [note('uno'), note('dos')];

    expect(splitFeatured(items)).toEqual({ featured: null, rest: items });
    expect(splitFeatured([])).toEqual({ featured: null, rest: [] });
  });
});
