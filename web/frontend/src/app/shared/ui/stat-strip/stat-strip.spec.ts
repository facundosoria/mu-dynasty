import { render, screen, within } from '@testing-library/angular';
import { Stat } from '../stat';
import { StatStrip } from './stat-strip';

describe('StatStrip', () => {
  it('is a named group of facts', async () => {
    await render(
      `<mu-stat-strip label="Datos clave">
        <mu-stat label="Drop" value="70%" />
        <mu-stat label="Nivel máximo" value="400" />
      </mu-stat-strip>`,
      { imports: [Stat, StatStrip] },
    );

    const strip = screen.getByRole('group', { name: 'Datos clave' });

    expect(within(strip).getByText('70%')).toBeTruthy();
    expect(within(strip).getByText('400')).toBeTruthy();
  });
});
