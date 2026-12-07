import { render, screen } from '@testing-library/angular';
import { EmptyState } from './empty-state';

describe('EmptyState', () => {
  it('says there is nothing and what to do', async () => {
    const { container } = await render(
      `<mu-empty-state title="Todavía no hay noticias" icon="scroll">
        <a href="/x">Seguinos en Discord</a>
      </mu-empty-state>`,
      { imports: [EmptyState] },
    );

    expect(screen.getByText('Todavía no hay noticias')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Seguinos en Discord' })).toBeTruthy();
    expect(container.querySelector('mu-icon')).not.toBeNull();
    expect(container.querySelector('mu-empty-state')?.hasAttribute('title')).toBe(false);
  });
});
