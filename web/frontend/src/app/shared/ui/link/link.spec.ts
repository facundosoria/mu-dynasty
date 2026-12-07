import { render, screen } from '@testing-library/angular';
import { Link } from './link';

describe('Link', () => {
  it('is a plain link by default', async () => {
    await render('<a mu-link href="/info">Información</a>', { imports: [Link] });
    const link = screen.getByRole('link', { name: 'Información' });

    expect(link.getAttribute('data-variant')).toBe('default');
    expect(link.hasAttribute('target')).toBe(false);
    expect(link.hasAttribute('rel')).toBe(false);
  });

  it.each(['nav', 'accent', 'rose', 'muted'])('has the %s variant', async (variant) => {
    await render(`<a mu-link variant="${variant}" href="/x" aria-current="page">Ir</a>`, {
      imports: [Link],
    });

    const link = screen.getByRole('link', { name: 'Ir', current: 'page' });

    expect(link.getAttribute('data-variant')).toBe(variant);
  });

  it('opens an external link apart and says so', async () => {
    await render('<a mu-link external href="https://example.com">Foro</a>', { imports: [Link] });
    const link = screen.getByRole('link', { name: 'Foro (se abre en otra pestaña)' });

    expect(link.getAttribute('target')).toBe('_blank');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
    expect(link.querySelector('mu-icon')).not.toBeNull();
  });
});
