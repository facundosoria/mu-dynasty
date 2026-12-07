import type { ServerStatus } from '@data-access/models';
import { render } from '@testing-library/angular';
import { buildServerStatus } from '../../../testing/factories';
import { ServerStatusPill } from './server-status-pill';

async function show(status: ServerStatus | null, showPlayers = true) {
  const { fixture } = await render(ServerStatusPill, { inputs: { status, showPlayers } });
  return fixture.nativeElement as HTMLElement;
}

describe('ServerStatusPill', () => {
  it.each([
    ['online', 184, 'En línea · 184 jugadores'],
    ['online', 1, 'En línea · 1 jugador'],
    ['online', 1250, 'En línea · 1.250 jugadores'],
    ['offline', 0, 'Fuera de línea'],
    ['maintenance', 0, 'En mantenimiento'],
  ] as const)('says in text that the server is %s (%i)', async (state, playersOnline, text) => {
    const host = await show(buildServerStatus({ state, playersOnline }));

    expect(host.textContent.trim()).toBe(text);
    expect(host.getAttribute('aria-live')).toBe('polite');
    expect(host.getAttribute('data-state')).toBe(state);
    expect(host.querySelector('.dot')?.getAttribute('aria-hidden')).toBe('true');
  });

  it('can leave the players out', async () => {
    const host = await show(buildServerStatus(), false);

    expect(host.textContent.trim()).toBe('En línea');
  });

  it('says when the state is not known', async () => {
    const host = await show(null);

    expect(host.textContent.trim()).toBe('Estado no disponible');
    expect(host.getAttribute('data-state')).toBe('unknown');
  });
});
