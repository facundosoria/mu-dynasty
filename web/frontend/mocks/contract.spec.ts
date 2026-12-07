import { randomUUID } from 'node:crypto';
import { readFileSync } from 'node:fs';
import type { Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { parse } from 'yaml';
import type { ZodType } from 'zod';
import * as schemas from '../src/app/data-access/generated/schemas/index.zod';
import { buildCreateAccountRequest } from '../src/testing/factories';
import { createMockApp } from './app';
import { siteSettingsFor } from './fixtures/core';
import { SCENARIO_NAMES, type ScenarioName } from './scenario';

const METHODS = ['get', 'post', 'put', 'patch', 'delete'] as const;
const CONTRACT = new URL('../../api/openapi.yaml', import.meta.url);

/** A value for every required parameter of the contract. */
const PATHS: Record<string, string> = {
  '/news/{slug}': '/news/anunciamos-la-gran-apertura',
  '/pages/{slug}': '/pages/reglas',
  '/ranking/characters/{name}': '/ranking/characters/Korven',
  '/ranking/pk': '/ranking/pk?kind=killers',
};

interface Operation {
  readonly id: string;
  readonly method: string;
  readonly path: string;
  readonly successStatus: string;
}

interface Contract {
  readonly paths: Record<
    string,
    Partial<Record<string, { operationId: string; responses: Record<string, unknown> }>>
  >;
}

const contract = parse(readFileSync(CONTRACT, 'utf8')) as Contract;

const OPERATIONS: readonly Operation[] = Object.entries(contract.paths).flatMap(([path, item]) =>
  METHODS.flatMap((method) => {
    const operation = item[method];
    if (!operation) return [];
    const successStatus = Object.keys(operation.responses).find((code) => code.startsWith('2'));
    return [
      {
        id: operation.operationId,
        method: method.toUpperCase(),
        path: PATHS[path] ?? path,
        successStatus: successStatus ?? '200',
      },
    ];
  }),
);

function schemaOf(operation: Operation, response: string): ZodType {
  const name = `${operation.id.charAt(0).toUpperCase()}${operation.id.slice(1)}${response}Response`;
  const schema = (schemas as Record<string, unknown>)[name];
  if (!schema) throw new Error(`There is no generated schema ${name}`);
  return schema as ZodType;
}

function requestInit(operation: Operation, scenario: string): RequestInit {
  const headers: Record<string, string> = { cookie: `mu_scenario=${scenario}` };
  if (operation.method === 'GET') return { headers };
  headers['content-type'] = 'application/json';
  headers['idempotency-key'] = '7b0c1d0e-6a53-4c4f-9a1e-2f6f0b0d9c11';
  // The name of the example of the contract is taken in the mock.
  const account = buildCreateAccountRequest({ loginName: 'korven01' });
  return { method: operation.method, headers, body: JSON.stringify(account) };
}

let server: Server;
let origin = '';

/** The creation of an account has its own answers in some scenarios. */
const ACCOUNT_STATUS: Partial<Record<string, number>> = {
  errors: 503,
  'registration-closed': 503,
  'turnstile-fails': 422,
};

/**
 * Where the contract itself says an operation answers 404. Nothing else may answer outside
 * the 2xx of the operation, the cases above aside.
 */
const MISSING: Partial<Record<string, (scenario: ScenarioName) => boolean>> = {
  // «Responde 404 mientras `features.launcher` sea `false`».
  getClientManifest: (scenario) => !siteSettingsFor(scenario).features.launcher,
};

function expectedStatus(operation: Operation, scenario: ScenarioName): number {
  const own = operation.id === 'createAccount' ? ACCOUNT_STATUS[scenario] : undefined;
  if (own !== undefined) return own;
  if (scenario === 'errors') return 500;
  return MISSING[operation.id]?.(scenario) ? 404 : Number(operation.successStatus);
}

/** The schema of an answer: errors without one of their own use the default. */
function errorSchemaOf(operation: Operation, status: number): string {
  return status === 500 ? 'Default' : String(status);
}

beforeAll(async () => {
  server = createMockApp().listen(0);
  await new Promise((resolve) => server.once('listening', resolve));
  origin = `http://127.0.0.1:${String((server.address() as AddressInfo).port)}/api`;
});

afterAll(() => {
  server.closeAllConnections();
  server.close();
});

describe('mock contract', () => {
  it('covers the nineteen operations of the contract', () => {
    expect(OPERATIONS).toHaveLength(19);
  });

  it('expects the manifest of the client to be missing wherever there is no launcher', () => {
    const manifest = OPERATIONS.find(({ id }) => id === 'getClientManifest');
    if (!manifest) throw new Error('The contract lost getClientManifest');

    expect(expectedStatus(manifest, 'launcher')).toBe(200);
    expect(expectedStatus(manifest, 'live')).toBe(404);
    expect(expectedStatus(manifest, 'errors')).toBe(500);
    expect(Object.keys(MISSING)).toEqual(['getClientManifest']);
  });

  describe.each(SCENARIO_NAMES)('in the %s scenario', { concurrent: true }, (scenario) => {
    it.each(OPERATIONS)('$id answers as the contract says', async (operation) => {
      const call = fetch(origin + operation.path, requestInit(operation, scenario));
      if (scenario === 'network-down') {
        await expect(call).rejects.toThrow('fetch failed');
        return;
      }

      const response = await call;
      const status = expectedStatus(operation, scenario);
      const fails = status !== Number(operation.successStatus);
      expect(response.status).toBe(status);
      expect(response.headers.get('content-type')).toContain(
        fails ? 'application/problem+json' : 'application/json',
      );

      const body: unknown = await response.json();
      const schema = schemaOf(operation, errorSchemaOf(operation, status));
      // Zod drops unknown keys, so the comparison also rejects fields the contract lacks.
      expect(schema.parse(body)).toEqual(body);
    });
  });
});

describe('createAccount in the contract', () => {
  const send = (session: string, body: unknown, scenario = 'pre-launch'): Promise<Response> =>
    fetch(`${origin}/accounts`, {
      method: 'POST',
      headers: {
        cookie: `mu_scenario=${scenario}; mu_accounts_session=${session}`,
        'content-type': 'application/json',
        'idempotency-key': randomUUID(),
      },
      body: JSON.stringify(body),
    });

  const request = buildCreateAccountRequest({ loginName: 'korven01' });

  async function expectAnswer(response: Response, status: number): Promise<void> {
    expect(response.status).toBe(status);
    const name = `CreateAccount${String(status)}Response`;
    const body: unknown = await response.json();
    expect((schemas as unknown as Record<string, ZodType>)[name]?.parse(body)).toEqual(body);
  }

  it.each([
    [201, request],
    [400, buildCreateAccountRequest({ loginName: 'a' })],
    [409, buildCreateAccountRequest({ loginName: 'admin' })],
    [422, buildCreateAccountRequest({ loginName: 'korven02', password: 'password1' })],
  ])('answers a %i as the contract says', async (status, body) => {
    await expectAnswer(await send(`status-${String(status)}`, body), status);
  });

  it('answers a 429 as the contract says', async () => {
    for (let attempt = 0; attempt < 5; attempt++) await send('limit', { ...request });

    await expectAnswer(await send('limit', request), 429);
  });

  it('answers a 503 as the contract says', async () => {
    await expectAnswer(await send('closed', request, 'registration-closed'), 503);
  });
});
