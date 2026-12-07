import { render, screen } from '@testing-library/angular';
import { SectionHeader } from './section-header';

describe('SectionHeader', () => {
  it('is a second level heading with its action', async () => {
    const { container } = await render(
      `<mu-section-header title="Qué tiene de especial">
        <a muSectionAction href="/informacion">Ver todo</a>
      </mu-section-header>`,
      { imports: [SectionHeader] },
    );

    expect(screen.getByRole('heading', { level: 2, name: 'Qué tiene de especial' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Ver todo' })).toBeTruthy();
    // No tooltip over the block.
    expect(container.querySelector('mu-section-header')?.hasAttribute('title')).toBe(false);
  });

  it('can be a third level heading', async () => {
    await render('<mu-section-header title="Eventos" [level]="3" />', {
      imports: [SectionHeader],
    });

    expect(screen.getByRole('heading', { level: 3, name: 'Eventos' })).toBeTruthy();
  });
});
