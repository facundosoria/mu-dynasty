import { signal } from '@angular/core';
import { ViewportService } from '@core';
import { render, screen, within } from '@testing-library/angular';
import { buildPlayerCommand, buildServerInfo } from '../../../../../testing/factories';
import { CommandsSection } from './commands-section';

const info = buildServerInfo({
  commands: [
    buildPlayerCommand(),
    buildPlayerCommand({ command: '/pkclear', usage: '/pkclear', cost: 'A confirmar' }),
  ],
});

const show = (wide: boolean) =>
  render(CommandsSection, {
    inputs: { state: { status: 'ready', value: info, refreshing: false } },
    providers: [{ provide: ViewportService, useValue: { atLeast: () => signal(wide) } }],
  });

describe('CommandsSection', () => {
  it('shows each command with its cost, free when it has none', async () => {
    await show(true);

    const table = screen.getByRole('table', { name: 'Comandos de jugador' });
    expect(within(table).getByRole('row', { name: /\/post <mensaje>.*Gratis/ })).toBeTruthy();
    expect(within(table).getByRole('row', { name: /\/pkclear.*A confirmar/ })).toBeTruthy();
  });

  it('shows them as a list in a narrow window', async () => {
    await show(false);

    expect(screen.queryByRole('table')).toBeNull();
    const items = screen.getAllByRole('listitem').map((item) => item.textContent);
    expect(items[0]).toContain('Gratis');
    expect(items[1]).toContain('A confirmar');
  });
});
