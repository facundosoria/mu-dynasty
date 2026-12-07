import { render, screen } from '@testing-library/angular';
import { Breadcrumbs } from './breadcrumbs';

describe('Breadcrumbs', () => {
  it('links the visitable steps and marks the last one as current', async () => {
    await render(Breadcrumbs, {
      inputs: {
        items: [
          { label: 'Wiki', href: '/wiki' },
          { label: 'Objetos', href: null },
          { label: 'Kris', href: '/wiki/items/kris' },
        ],
      },
    });

    expect(screen.getByRole('navigation', { name: 'Ruta de navegación' })).toBeTruthy();
    expect(screen.getAllByRole('listitem')).toHaveLength(3);
    expect(screen.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual(['/wiki']);
    expect(screen.getByText('Kris').getAttribute('aria-current')).toBe('page');
    expect(screen.getByText('Objetos').hasAttribute('aria-current')).toBe(false);
  });
});
