import type { Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import type {
  CharacterRankEntry,
  CharacterRankingPage,
  GuildRankingPage,
  PkRankingPage,
  ValidationProblemDetail,
} from '../../src/app/data-access/models';
import { createMockApp } from '../app';
import type { ScenarioName } from '../scenario';
import { RANKING_AGE_MS } from './ranking';

let server: Server;
let origin = '';

beforeAll(async () => {
  server = createMockApp().listen(0);
  await new Promise((resolve) => server.once('listening', resolve));
  origin = `http://127.0.0.1:${String((server.address() as AddressInfo).port)}/api/ranking`;
});

afterAll(() => {
  server.closeAllConnections();
  server.close();
});

async function ask(path: string, scenario: ScenarioName = 'live') {
  const response = await fetch(origin + path, { headers: { cookie: `mu_scenario=${scenario}` } });
  return { status: response.status, body: (await response.json()) as unknown };
}

const characters = async (path: string, scenario?: ScenarioName) =>
  (await ask(path, scenario)).body as CharacterRankingPage;

describe('ranking handlers', () => {
  it('pages the characters by fifty, with a ranking three minutes old', async () => {
    const before = Date.now();

    const body = await characters('/characters?page=2');

    expect(body).toMatchObject({ page: 2, size: 50, totalItems: 240, totalPages: 5 });
    expect(body.items[0]?.rank).toBe(51);
    expect(body.onlineKnown).toBe(true);
    const age = before - Date.parse(body.updatedAt);
    expect(age).toBeGreaterThan(RANKING_AGE_MS - 5000);
    expect(age).toBeLessThanOrEqual(RANKING_AGE_MS);
  });

  it('filters by class and by who is online', async () => {
    const body = await characters('/characters?class=elf&online=true');

    expect(body.totalItems).toBeGreaterThan(0);
    expect(body.items.every((item) => item.online && item.class.family === 'elf')).toBe(true);
    expect(body.items[0]?.rank).toBe(1);
  });

  it('does not know who is online while the server is down', async () => {
    const body = await characters('/characters?online=true', 'live-offline');

    expect(body).toMatchObject({ onlineKnown: false, totalItems: 240 });
  });

  it.each(['pre-launch', 'pre-launch-confirmed', 'empty'] as const)(
    'lists nobody in the %s scenario',
    async (scenario) => {
      for (const path of ['/characters', '/guilds', '/pk?kind=killers', '/pk?kind=heroes']) {
        const body = (await ask(path, scenario)).body as GuildRankingPage;
        expect(body).toMatchObject({ items: [], totalItems: 0, totalPages: 0 });
      }
    },
  );

  it('answers a page after the last one without items', async () => {
    const answered = await ask('/guilds?page=9');
    const status = answered.status;
    const body = answered.body as GuildRankingPage;

    expect(status).toBe(200);
    expect(body).toMatchObject({ items: [], totalItems: 60, totalPages: 2 });
  });

  it('lists the killers and the heroes', async () => {
    const killers = (await ask('/pk?kind=killers')).body as PkRankingPage;
    const heroes = (await ask('/pk?kind=heroes')).body as PkRankingPage;

    expect(killers.totalItems).toBe(40);
    expect(heroes.totalItems).toBe(25);
  });

  it('finds a character whatever the case of its name, within a class', async () => {
    const all = (await ask('/characters/kORVEN')).body as CharacterRankEntry;
    const knights = (await ask('/characters/Korven?class=dk')).body as CharacterRankEntry;

    expect(all).toMatchObject({ name: 'Korven', rank: 57 });
    expect(knights.rank).toBeLessThan(57);
  });

  it.each(['/characters/Nadie', '/characters/Korven?class=elf'])(
    'answers 404 for %s',
    async (path) => {
      const answered = await ask(path);
      const status = answered.status;
      const body = answered.body as { code: string };

      expect(status).toBe(404);
      expect(body.code).toBe('not-found');
    },
  );

  it.each([
    ['/characters?size=101', 'size'],
    ['/characters?class=orco', 'class'],
    ['/characters/Korven?class=orco', 'class'],
    ['/guilds?page=0', 'page'],
    ['/pk', 'kind'],
  ])('rejects %s', async (path, field) => {
    const answered = await ask(path);
    const status = answered.status;
    const body = answered.body as ValidationProblemDetail;

    expect(status).toBe(400);
    expect(body.errors.map((error) => error.field)).toEqual([field]);
  });
});
