import { render, screen } from '@testing-library/angular';
import { Alert } from './alert';

describe('Alert', () => {
  it.each([
    ['info', 'status', 'Información:'],
    ['success', 'status', 'Listo:'],
    ['warning', 'status', 'Atención:'],
    ['danger', 'alert', 'Error:'],
  ])('announces a %s message as %s, in words', async (tone, role, word) => {
    await render(`<mu-alert tone="${tone}" title="Aviso">El detalle.</mu-alert>`, {
      imports: [Alert],
    });

    const alert = screen.getByRole(role);

    expect(alert.textContent).toContain(word);
    expect(alert.textContent).toContain('Aviso');
    expect(alert.textContent).toContain('El detalle.');
    expect(alert.hasAttribute('title')).toBe(false);
  });

  it('is an information without a title by default', async () => {
    const { container } = await render('<mu-alert>Solo texto.</mu-alert>', { imports: [Alert] });

    expect(screen.getByRole('status').getAttribute('data-tone')).toBe('info');
    expect(container.querySelector('.title')).toBeNull();
  });
});
