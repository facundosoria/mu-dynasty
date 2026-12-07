import { render, screen } from '@testing-library/angular';
import { Badge } from './badge';

describe('Badge', () => {
  it('is an outlined amethyst label by default', async () => {
    await render('<mu-badge>Nuevo</mu-badge>', { imports: [Badge] });
    const badge = screen.getByText('Nuevo');

    expect(badge.getAttribute('data-tone')).toBe('amethyst');
    expect(badge.classList).not.toContain('is-solid');
  });

  it.each(['rose', 'neutral', 'success', 'warning'])('can be a solid %s tag', async (tone) => {
    await render(`<mu-badge tone="${tone}" solid>A confirmar</mu-badge>`, { imports: [Badge] });
    const badge = screen.getByText('A confirmar');

    expect(badge.getAttribute('data-tone')).toBe(tone);
    expect(badge.classList).toContain('is-solid');
  });
});
