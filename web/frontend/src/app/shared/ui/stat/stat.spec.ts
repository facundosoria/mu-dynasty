import { render, screen } from '@testing-library/angular';
import { Stat } from './stat';

describe('Stat', () => {
  it('shows what a figure is, and the figure', async () => {
    await render('<mu-stat label="Experiencia" value="500%" />', { imports: [Stat] });

    expect(screen.getByText('Experiencia').classList).toContain('mu-label');
    expect(screen.getByText('500%').classList).toContain('mu-display');
  });
});
