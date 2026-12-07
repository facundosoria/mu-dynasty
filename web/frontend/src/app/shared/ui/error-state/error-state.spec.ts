import { fireEvent, render, screen } from '@testing-library/angular';
import { ErrorState } from './error-state';

describe('ErrorState', () => {
  it('interrupts with the title, and only offers to retry', async () => {
    const retry = vi.fn();
    await render('<mu-error-state title="Algo salió mal" (retry)="retry()" />', {
      imports: [ErrorState],
      componentProperties: { retry },
    });

    expect(screen.getByRole('alert').textContent).toContain('Algo salió mal');
    expect(screen.getByRole('alert').textContent).not.toContain('Código de soporte');
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));

    expect(retry).toHaveBeenCalled();
  });

  it('shows the advice and the support code', async () => {
    await render(
      '<mu-error-state title="Algo salió mal" action="Probá de nuevo." supportCode="abc123" />',
      { imports: [ErrorState] },
    );

    expect(screen.getByText('Probá de nuevo.')).toBeTruthy();
    expect(screen.getByText('abc123').parentElement?.textContent).toBe('Código de soporte: abc123');
  });

  it('waits its turn when there is no connection', async () => {
    await render('<mu-error-state title="Sin conexión" offline />', { imports: [ErrorState] });

    expect(screen.queryByRole('alert')).toBeNull();
    expect(screen.getByRole('status').classList).toContain('is-offline');
  });
});
