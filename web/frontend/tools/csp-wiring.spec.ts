// The policy each build serves: `server.ts` decides it from the build configuration, so this
// builds both and asks the server that came out. `csp.spec.ts` only covers the pure function.
import { execFileSync, spawn, type ChildProcess, type SpawnSyncReturns } from 'node:child_process';
import { rmSync } from 'node:fs';
import { request } from 'node:http';
import { createServer, type AddressInfo } from 'node:net';
import { join } from 'node:path';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { stampPlaceholder } from '../src/server/stamp-placeholder';

const frontend = join(import.meta.dirname, '..');
const output = join(frontend, 'reports/csp-wiring');
const NG = join(frontend, 'node_modules/@angular/cli/bin/ng.js');
/**
 * Both builds, one after the other, each with the prerender of the whole wiki. Measured with the
 * machine busy, running other suites at the same time, they take 266 s together (118 and 148); the
 * limit only has to catch a build that never ends, so it leaves three times that.
 */
const BUILD_AND_START_MS = 900_000;
/** A prerendered page: it needs no API behind the server. */
const PAGE = '/wiki';

interface Answer {
  readonly status: number;
  readonly policy: string;
  readonly body: string;
}

interface Built {
  readonly port: number;
  /** Everything the server wrote to its error log. */
  readonly errors: () => string;
}

async function freePort(): Promise<number> {
  const probe = createServer();
  await new Promise<void>((resolve) => probe.listen(0, '127.0.0.1', resolve));
  const { port } = probe.address() as AddressInfo;
  await new Promise((resolve) => probe.close(resolve));
  return port;
}

/** Every server started, even if the setup failed halfway. */
const servers: ChildProcess[] = [];

/**
 * Builds without the persistent cache, which Angular leaves off when `CI` is set: its
 * database is native code, and on Windows other builds may be using it.
 */
function build(configuration: string, dist: string): void {
  const started = Date.now();
  try {
    execFileSync(
      process.execPath,
      [NG, 'build', '--configuration', configuration, '--output-path', dist],
      { cwd: frontend, stdio: 'pipe', env: { ...process.env, CI: 'true' } },
    );
  } catch (error) {
    // A crash of the process leaves nothing in its output: the status is all there is.
    const { status, signal, stderr } = error as SpawnSyncReturns<Buffer>;
    const outcome = `status ${String(status)}, signal ${String(signal)}`;
    throw new Error(`ng build ${configuration} ended with ${outcome}: ${String(stderr)}`, {
      cause: error,
    });
  }
  const seconds = Math.round((Date.now() - started) / 1000);
  // The measure the limit above comes from: `--reporter verbose` shows it.
  console.log(`ng build ${configuration}: ${String(seconds)} s`);
}

async function buildAndStart(configuration: 'mock' | 'production'): Promise<Built> {
  const dist = join(output, configuration);
  build(configuration, dist);
  stampPlaceholder(dist);

  const port = await freePort();
  // Where nobody listens, whatever mock server another run has up on the usual port.
  const api = `http://127.0.0.1:${String(await freePort())}`;
  const server = spawn(process.execPath, [join(dist, 'server/server.mjs')], {
    env: { ...process.env, PORT: String(port), NG_ALLOWED_HOSTS: 'localhost', MU_API_ORIGIN: api },
    stdio: 'pipe',
  });
  servers.push(server);
  let errors = '';
  server.stderr.on('data', (chunk: Buffer) => (errors += chunk.toString()));
  await new Promise<void>((resolve, reject) => {
    server.stdout.on('data', (chunk: Buffer) => {
      if (chunk.toString().includes('listening')) resolve();
    });
    server.on('exit', () => {
      reject(new Error(`The ${configuration} server stopped: ${errors}`));
    });
  });
  return { port, errors: () => errors };
}

/** `path` goes into the request line as it is written. */
function ask({ port }: Built, path: string): Promise<Answer> {
  return new Promise((resolve, reject) => {
    request({ host: 'localhost', port, path }, (response) => {
      let body = '';
      response.setEncoding('utf8');
      response.on('data', (chunk: string) => (body += chunk));
      response.on('end', () => {
        resolve({
          body,
          status: response.statusCode ?? 0,
          policy: String(response.headers['content-security-policy'] ?? ''),
        });
      });
    })
      .on('error', reject)
      .end();
  });
}

const directives = (policy: string): string[] =>
  policy.split('; ').map((directive) => directive.replace(/'nonce-[^']+'/, "'nonce'"));

describe('the policy of each build', () => {
  let mock: Built;
  let production: Built;

  beforeAll(async () => {
    mock = await buildAndStart('mock');
    production = await buildAndStart('production');
  }, BUILD_AND_START_MS);

  afterAll(() => {
    for (const server of servers) server.kill();
    rmSync(output, { recursive: true, force: true });
  });

  it('upgrades insecure requests in production', async () => {
    const { status, policy } = await ask(production, PAGE);

    expect(status).toBe(200);
    expect(directives(policy)).toContain('upgrade-insecure-requests');
  });

  it('gives the script of the page the nonce of the response, in both builds', async () => {
    for (const built of [mock, production]) {
      const { body, policy } = await ask(built, PAGE);
      const nonce = /'nonce-([^']+)'/.exec(policy)?.[1] ?? 'none';

      const script = /<script nonce="([^"]*)">[^<]*localStorage/.exec(body);

      expect(script?.[1]).toBe(nonce);
    }
  });

  it('leaves only that directive out of the mock build, served over plain HTTP', async () => {
    const [plain, real] = await Promise.all([ask(mock, PAGE), ask(production, PAGE)]);

    expect(plain.status).toBe(200);
    expect(directives(plain.policy)).toEqual(
      directives(real.policy).filter((directive) => directive !== 'upgrade-insecure-requests'),
    );
  });

  // The mock build forwards the item icons to the API origin, where nothing listens here.
  it('forwards the item icons in the mock build alone, and nothing beside them', async () => {
    await expect(ask(mock, '/img/items/item_8_1_0.png')).rejects.toThrow();
    expect((await ask(mock, '/img/items/%2e%2e/%2e%2e/healthz')).status).toBe(404);
    expect((await ask(production, '/img/items/item_8_1_0.png')).status).toBe(404);
  });

  it.each(['//other.host/api/x', '/\\other.host/x', 'http://other.host/api/x'])(
    'answers %s with a 400 and logs nothing',
    async (target) => {
      for (const built of [mock, production]) {
        expect((await ask(built, target)).status).toBe(400);
        expect(built.errors()).toBe('');
      }
    },
  );
});
