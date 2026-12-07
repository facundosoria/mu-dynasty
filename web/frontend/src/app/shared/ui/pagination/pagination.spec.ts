import { fireEvent, render, screen } from '@testing-library/angular';
import { pageItems } from './page-items';
import { Pagination } from './pagination';

async function setup(page: number, totalPages: number) {
  const changes: number[] = [];
  await render(
    `<mu-pagination
       label="Páginas"
       [page]="page"
       [totalPages]="totalPages"
       (pageChange)="changed($event)"
     />`,
    {
      imports: [Pagination],
      componentProperties: { page, totalPages, changed: (value: number) => changes.push(value) },
    },
  );
  const shown = () =>
    screen
      .queryAllByRole('button', { name: /^Página \d/ })
      .map((button) => button.textContent.trim());
  const click = (name: string) => fireEvent.click(screen.getByRole('button', { name }));
  return { changes, shown, click };
}

describe('pageItems', () => {
  it.each([
    [1, 1, [1]],
    [1, 2, [1, 2]],
    [4, 7, [1, 2, 3, 4, 5, 6, 7]],
    [1, 50, [1, 2, 3, 4, 5, 'gap-end', 50]],
    [4, 50, [1, 2, 3, 4, 5, 'gap-end', 50]],
    [5, 50, [1, 'gap-start', 4, 5, 6, 'gap-end', 50]],
  ])('with page %i of %i', (page, total, expected) => {
    expect(pageItems(page, total)).toEqual(expected);
  });

  it.each([
    [46, [1, 'gap-start', 45, 46, 47, 'gap-end', 50]],
    [47, [1, 'gap-start', 46, 47, 48, 49, 50]],
    [50, [1, 'gap-start', 46, 47, 48, 49, 50]],
  ])('near the end, at page %i', (page, expected) => {
    expect(pageItems(page, 50)).toEqual(expected);
  });
});

describe('Pagination', () => {
  it('renders nothing for a single page', async () => {
    await setup(1, 1);

    expect(screen.queryByRole('navigation')).toBeNull();
  });

  it.each([
    [1, 2, ['1', '2']],
    [3, 7, ['1', '2', '3', '4', '5', '6', '7']],
    [25, 50, ['1', '24', '25', '26', '50']],
  ])('shows the pages around %i of %i', async (page, total, expected) => {
    const { shown } = await setup(page, total);

    expect(screen.getByRole('navigation', { name: 'Páginas' })).toBeTruthy();
    expect(shown()).toEqual(expected);
    expect(
      screen.getByRole('button', { name: `Página ${String(page)}` }).getAttribute('aria-current'),
    ).toBe('page');
  });

  it('asks for the chosen, previous and next page', async () => {
    const { changes, click } = await setup(3, 7);

    click('Página 5');
    click('Página anterior');
    click('Página siguiente');
    click('Página 3');

    expect(changes).toEqual([5, 2, 4]);
  });

  it.each([
    [1, 'Página anterior'],
    [7, 'Página siguiente'],
  ])('does not go beyond the ends from %i', async (page, name) => {
    const { changes, click } = await setup(page, 7);

    expect(screen.getByRole('button', { name }).getAttribute('aria-disabled')).toBe('true');
    click(name);
    expect(changes).toEqual([]);
  });
});
