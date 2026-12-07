import { fireEvent, render, screen, within } from '@testing-library/angular';
import { buildRate, buildServerInfo } from '../../../../../testing/factories';
import { RatesSection } from './rates-section';

const info = buildServerInfo({
  rates: [
    buildRate({ note: 'Sin eventos.' }),
    buildRate({ key: 'zen', label: 'Zen', value: 'A confirmar' }),
  ],
});

describe('RatesSection', () => {
  it('shows each rate with its value and its note', async () => {
    await render(RatesSection, {
      inputs: { state: { status: 'ready', value: info, refreshing: false } },
    });

    const table = screen.getByRole('table', { name: 'Rates del servidor' });
    expect(within(table).getByRole('row', { name: /Experiencia 500% Sin eventos\./ })).toBeTruthy();
    expect(within(table).getByRole('row', { name: /Zen A confirmar/ })).toBeTruthy();
  });

  it('has the shape of the table while it loads', async () => {
    const { container } = await render(RatesSection, {
      inputs: { state: { status: 'loading' } },
    });

    expect(container.querySelectorAll('mu-skeleton')).toHaveLength(6);
  });

  it('asks again after a failure', async () => {
    const retry = vi.fn();
    await render(RatesSection, { inputs: { state: { status: 'offline' } }, on: { retry } });

    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));

    expect(retry).toHaveBeenCalled();
  });
});
