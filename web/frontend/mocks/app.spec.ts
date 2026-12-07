import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import type { AddressInfo } from 'node:net';
import type { Server } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { afterAll, beforeAll, describe, expect, it, vi } from 'vitest';
import type { Launch, ServerStatus, SiteSettings } from '../src/app/data-access/models';
import { createMockApp } from './app';
import { IMMINENT_MS } from './handlers/core.handlers';
import type { ScenarioName } from './scenario';

let server: Server;
let origin = '';

beforeAll(async () => {
  server = createMockApp().listen(0);
  await new Promise((resolve) => server.once('listening', resolve));
  origin = `http://127.0.0.1:${String((server.address() as AddressInfo).port)}`;
});

afterAll(() => {
  server.close();
});

function get(path: string, scenario?: ScenarioName, extra = ''): Promise<Response> {
  const cookie = scenario ? `mu_scenario=${scenario}; ${extra}` : extra;
  return fetch(origin + path, { headers: { cookie } });
}

async function read<T>(path: string, scenario?: ScenarioName): Promise<T> {
  return (await (await get(path, scenario)).json()) as T;
}

describe('mock server', () => {
  it('answers its health check', async () => {
    expect(await (await get('/healthz')).text()).toBe('ok');
  });

  it('serves the item icons from the folder it is told, and 404 for a missing one', async () => {
    const folder = mkdtempSync(join(tmpdir(), 'mu-icons-'));
    writeFileSync(join(folder, 'item_8_1_0.png'), 'png');
    vi.stubEnv('MU_ITEM_IMAGES_DIR', folder);
    const icons = createMockApp().listen(0);
    await new Promise((resolve) => icons.once('listening', resolve));
    const base = `http://127.0.0.1:${String((icons.address() as AddressInfo).port)}/img/items`;

    const found = await fetch(`${base}/item_8_1_0.png`);
    const missing = await fetch(`${base}/item_0_0_0.png`);

    expect([found.status, found.headers.get('content-type')]).toEqual([200, 'image/png']);
    expect(missing.status).toBe(404);
    icons.close();
    vi.unstubAllEnvs();
    rmSync(folder, { recursive: true, force: true });
  });

  it('is in pre-launch without a cookie and live with the live scenario', async () => {
    expect((await read<Launch>('/api/launch')).phase).toBe('pre-launch');
    expect((await read<Launch>('/api/launch', 'live')).phase).toBe('live');
  });

  it('does not serve anything outside /api', async () => {
    expect((await get('/launch')).status).toBe(404);
  });

  it.each([
    ['/api/launch', 'no-store'],
    ['/api/server/status', 'public, max-age=10'],
    ['/api/site', 'public, max-age=60, stale-while-revalidate=300'],
    ['/api/server/info', 'public, max-age=300, stale-while-revalidate=600'],
    ['/api/events/next', 'public, max-age=30'],
    ['/api/news', 'public, max-age=300, stale-while-revalidate=3600'],
    ['/api/ranking/guilds', 'public, max-age=60'],
  ])('sends the cache policy of %s', async (path, policy) => {
    expect((await get(path)).headers.get('cache-control')).toBe(policy);
  });

  it('keeps a stored answer apart for each scenario', async () => {
    expect((await get('/api/server/status', 'live')).headers.get('vary')).toBe('Cookie');
  });

  it('never stores an error', async () => {
    const response = await get('/api/news', 'errors');

    expect(response.status).toBe(500);
    expect(response.headers.get('cache-control')).toBe('no-store');
    expect(response.headers.get('content-type')).toBe('application/problem+json');
  });

  it('cuts the connection when the network is down', async () => {
    await expect(get('/api/launch', 'network-down')).rejects.toThrow('fetch failed');
  });

  it('keeps the imminent countdown of a session fixed', async () => {
    const before = Date.now();
    const first = await get('/api/launch', 'launch-imminent');
    const cookie = first.headers.get('set-cookie')?.split(';')[0] ?? '';
    const opensAt = Date.parse(((await first.json()) as Launch).opensAt);

    const second = await get('/api/launch', 'launch-imminent', cookie);

    expect(opensAt - before).toBeGreaterThanOrEqual(IMMINENT_MS);
    expect(Date.parse(((await second.json()) as Launch).opensAt)).toBe(opensAt);
    expect(second.headers.get('set-cookie')).toBeNull();
  });

  it('opens the site and the server once the imminent countdown ends', async () => {
    const past = `mu_launch_at=${String(Date.now() - 1)}`;

    const launch = (await (await get('/api/launch', 'launch-imminent', past)).json()) as Launch;
    const status = (await (
      await get('/api/server/status', 'launch-imminent', past)
    ).json()) as ServerStatus;

    expect([launch.phase, status.state]).toEqual(['live', 'online']);
  });

  it.each([
    ['pre-launch', 'offline', 0],
    ['live', 'online', 184],
    ['live-offline', 'offline', 0],
    ['maintenance', 'maintenance', 0],
  ] as const)('reports the server of %s as %s', async (scenario, state, playersOnline) => {
    expect(await read<ServerStatus>('/api/server/status', scenario)).toMatchObject({
      state,
      playersOnline,
    });
  });

  it('turns the features on and off per scenario', async () => {
    const closed = await read<SiteSettings>('/api/site', 'registration-closed');
    const launcher = await read<SiteSettings>('/api/site', 'launcher');

    expect(closed.features.registration).toBe(false);
    expect(launcher.features.launcher).toBe(true);
  });
});
