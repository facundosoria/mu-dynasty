import { randomUUID } from 'node:crypto';
import { getResponse } from 'msw';
import { beforeEach, describe, expect, it } from 'vitest';
import type { CreateAccountRequest } from '../../src/app/data-access/models';
import { buildCreateAccountRequest } from '../../src/testing/factories';
import { FAILING_TOKEN } from '../fixtures/accounts';
import type { ScenarioName } from '../scenario';
import { createAccountHandlers } from './accounts';

interface Sent {
  readonly status: number;
  readonly body: Record<string, unknown>;
  readonly retryAfter: string | null;
}

interface Options {
  readonly key?: string | null;
  readonly scenario?: ScenarioName;
  readonly session?: string;
}

const account = (overrides: Partial<CreateAccountRequest> = {}): CreateAccountRequest =>
  buildCreateAccountRequest({ loginName: 'korven01', ...overrides });

describe('createAccount in the mock', () => {
  let now = 0;
  let handlers = createAccountHandlers(() => now);

  beforeEach(() => {
    now = Date.parse('2026-12-02T18:30:00Z');
    handlers = createAccountHandlers(() => now);
  });

  async function send(body: unknown, options: Options = {}): Promise<Sent> {
    const { key = randomUUID(), scenario = 'pre-launch', session = '' } = options;
    const headers: Record<string, string> = {
      'content-type': 'application/json',
      cookie: `mu_scenario=${scenario}; mu_accounts_session=${session}`,
    };
    if (key !== null) headers['idempotency-key'] = key;
    const request = new Request('http://localhost/api/accounts', {
      method: 'POST',
      headers,
      body: typeof body === 'string' ? body : JSON.stringify(body),
    });
    const response = await getResponse(handlers, request);
    if (!response) throw new Error('Nothing answered');
    return {
      status: response.status,
      body: (await response.json()) as Record<string, unknown>,
      retryAfter: response.headers.get('retry-after'),
    };
  }

  it('refuses a request without a key, or with one that is not a UUID', async () => {
    for (const [key, code] of [
      [null, 'required'],
      ['abc', 'format'],
    ] as const) {
      const sent = await send(account(), { key });

      expect(sent.status).toBe(400);
      expect(sent.body['errors']).toMatchObject([{ field: 'Idempotency-Key', code }]);
    }
  });

  it('answers the same key and body as before, without doing it again', async () => {
    const key = randomUUID();
    const first = await send(account(), { key });
    now += 5000;

    // The retry carries a new token of Turnstile.
    const again = await send(account({ turnstileToken: 'another' }), { key });

    expect(first.status).toBe(201);
    expect(again).toEqual(first);
  });

  it('decides again when the same key arrives with another body', async () => {
    const key = randomUUID();
    await send(account(), { key });

    expect((await send(account({ loginName: 'korven02' }), { key })).status).toBe(201);
  });

  it('limits the sixth request of a minute, and lets one through after the wait', async () => {
    for (let n = 0; n < 5; n++) await send(account({ loginName: `korven${String(n)}` }));

    const sixth = await send(account({ loginName: 'korven9' }));
    now += 29_000;
    const early = await send(account({ loginName: 'korven9' }));
    now += 1000;
    const later = await send(account({ loginName: 'korven9' }));

    expect([sixth.status, early.status, later.status]).toEqual([429, 429, 201]);
    expect(sixth.retryAfter).toBe('30');
    expect(sixth.body['code']).toBe('rate-limited');
  });

  it('forgets the attempts of more than a minute ago', async () => {
    for (let n = 0; n < 5; n++) await send(account({ loginName: `korven${String(n)}` }));
    now += 60_000;

    expect((await send(account({ loginName: 'korven9' }))).status).toBe(201);
  });

  it('lists the fields that break the contract', async () => {
    const sent = await send({
      ...account({ loginName: 'ab', email: 'no', password: '' }),
      acceptedTerms: false,
      extra: 1,
    });

    expect(sent.status).toBe(400);
    expect(sent.body['errors']).toMatchObject([
      { field: 'loginName', code: 'min-length' },
      { field: 'email', code: 'format' },
      { field: 'password', code: 'required' },
      { field: 'password', code: 'required' },
      { field: 'acceptedTerms', code: 'must-be-true' },
      { field: 'extra', code: 'format' },
    ]);
  });

  it('treats a body that is not an object as empty', async () => {
    for (const body of ['not json', '7']) {
      expect((await send(body)).body['code']).toBe('validation');
    }
  });

  it('checks the contract before Turnstile', async () => {
    const sent = await send(account({ loginName: 'a', turnstileToken: FAILING_TOKEN }));

    expect(sent.body['code']).toBe('validation');
  });

  it('rejects the failing token, before looking at the password', async () => {
    const sent = await send(account({ turnstileToken: FAILING_TOKEN, password: 'password1' }));

    expect(sent.status).toBe(422);
    expect(sent.body['code']).toBe('turnstile-failed');
  });

  it('rejects every token in the turnstile-fails scenario', async () => {
    const sent = await send(account(), { scenario: 'turnstile-fails' });

    expect(sent.body['code']).toBe('turnstile-failed');
  });

  it.each(['password1', '12345678', 'qwerty123'])(
    'rejects %s as compromised, before looking at the name',
    async (password) => {
      const sent = await send(account({ loginName: 'admin', password }));

      expect(sent.status).toBe(422);
      expect(sent.body['code']).toBe('password-compromised');
    },
  );

  it.each(['admin', 'TEST', 'Aldara01'])('offers three names when %s is taken', async (name) => {
    const sent = await send(account({ loginName: name }));
    const suggestions = sent.body['suggestions'] as string[];

    expect(sent.status).toBe(409);
    expect(suggestions).toHaveLength(3);
    for (const suggestion of suggestions) expect(suggestion).toMatch(/^[A-Za-z0-9]{4,10}$/);
  });

  it('creates the account and remembers its name', async () => {
    const first = await send(account({ loginName: 'abcdefgh02' }));
    const second = await send(account({ loginName: 'ABCDEFGH02' }));

    expect(first).toMatchObject({
      status: 201,
      body: { loginName: 'abcdefgh02', createdAt: '2026-12-02T18:30:00.000Z' },
    });
    expect(second.status).toBe(409);
    expect(second.body['suggestions']).toEqual(['ABCDEFGH77', 'ABCDEFGHxx', 'ABCDEFGH10']);
  });

  it('keeps the memory of each session apart', async () => {
    await send(account(), { session: 'one' });

    expect((await send(account(), { session: 'two' })).status).toBe(201);
    expect((await send(account(), { session: 'one' })).status).toBe(409);
  });

  it('is closed in the registration-closed scenario, even without a key', async () => {
    const sent = await send(account(), { scenario: 'registration-closed', key: null });

    expect(sent.status).toBe(503);
    expect(sent.body['code']).toBe('registration-disabled');
  });
});
