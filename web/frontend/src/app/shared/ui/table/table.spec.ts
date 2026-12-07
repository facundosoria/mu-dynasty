import { render, screen } from '@testing-library/angular';
import { Table } from './table';

describe('Table', () => {
  it('only dresses the native table, comfortable by default', async () => {
    await render(
      `<table muTable><caption>Ranking</caption>
         <tbody><tr><th scope="row">Kundun</th><td data-numeric>400</td></tr></tbody>
       </table>
       <table muTable density="compact"><caption>Guilds</caption><tbody></tbody></table>`,
      { imports: [Table] },
    );
    const ranking = screen.getByRole('table', { name: 'Ranking' });

    expect(ranking.classList).toContain('mu-table');
    expect(ranking.getAttribute('data-density')).toBe('comfortable');
    expect(screen.getByRole('table', { name: 'Guilds' }).getAttribute('data-density')).toBe(
      'compact',
    );
    expect(screen.getByRole('rowheader', { name: 'Kundun' })).toBeTruthy();
  });
});
