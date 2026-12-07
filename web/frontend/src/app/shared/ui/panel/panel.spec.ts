import { render, screen } from '@testing-library/angular';
import { Panel } from './panel';

describe('Panel', () => {
  it('wraps its content on a medium surface', async () => {
    await render('<mu-panel>Contenido</mu-panel>', { imports: [Panel] });
    const panel = screen.getByText('Contenido');

    expect(panel.getAttribute('data-padding')).toBe('md');
    expect(panel.getAttribute('data-tone')).toBe('surface');
  });

  it('takes another padding and tone', async () => {
    await render('<mu-panel padding="lg" tone="strip">Franja</mu-panel>', { imports: [Panel] });
    const panel = screen.getByText('Franja');

    expect(panel.getAttribute('data-padding')).toBe('lg');
    expect(panel.getAttribute('data-tone')).toBe('strip');
  });
});
