// @vitest-environment node
import express, { type Express } from 'express';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { request, type IncomingHttpHeaders, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { htmlPolicy } from './html-response';

const PLACEHOLDER = 'pl4ceholder-of-the-build_0123456789abcdefgh';
const PAGE = `<script nonce="${PLACEHOLDER}"></script><h1>Umbra ñ</h1>`;
const NONCE = /'nonce-([^']+)'/;

interface Answer {
  readonly status: number;
  readonly headers: IncomingHttpHeaders;
  readonly body: string;
}

function routes(app: Express, folder: string): void {
  app.use(express.static(folder, { index: false }));
  app.get(['/send', '/registro'], (_request, response) => {
    response.send(PAGE);
  });
  // The way `@angular/ssr` writes: headers, flush, then the body in pieces.
  app.get('/stream', (_request, response) => {
    response.statusCode = 404;
    response.setHeader('content-type', 'text/html;charset=UTF-8');
    response.setHeader('etag', '"stored"');
    response.flushHeaders();
    const middle = PAGE.indexOf(PLACEHOLDER) + 5;
    response.write(Buffer.from(PAGE.slice(0, middle)), () => {
      response.end(PAGE.slice(middle));
    });
  });
  app.get('/head-object', (_request, response) => {
    response.writeHead(201, 'Made', { 'Content-Type': 'text/html' });
    response.end(PAGE);
  });
  app.get('/head-array', (_request, response) => {
    response.writeHead(200, ['Content-Type', 'text/html']);
    response.end(Buffer.from(PAGE).toString('base64'), 'base64');
  });
  app.get('/other-case', (_request, response) => {
    response.type('html').end(`<p>${PLACEHOLDER.toUpperCase()}</p>`);
  });
  app.get('/data', (_request, response) => {
    response.writeHead(200, { 'content-type': 'application/json' });
    response.write(`{"text":"${PLACEHOLDER}"`);
    response.end('}');
  });
  app.get(['/validators', '/validators.js'], (incoming, response) => {
    response.json({ match: incoming.headers['if-none-match'] ?? null });
  });
}

describe('htmlPolicy', () => {
  const folder = mkdtempSync(join(tmpdir(), 'mu-html-'));
  const logged: string[] = [];
  let server: Server;

  beforeAll(async () => {
    writeFileSync(join(folder, 'stored.html'), PAGE);
    writeFileSync(join(folder, 'plain.txt'), PLACEHOLDER);
    const app = express();
    app.use(htmlPolicy({ placeholder: PLACEHOLDER, log: (message) => logged.push(message) }));
    routes(app, folder);
    await new Promise<void>((resolve) => {
      server = app.listen(0, '127.0.0.1', () => {
        resolve();
      });
    });
  });

  afterAll(() => {
    server.close();
    rmSync(folder, { recursive: true, force: true });
  });

  function ask(
    path: string,
    method = 'GET',
    headers: Record<string, string> = {},
  ): Promise<Answer> {
    const { port } = server.address() as AddressInfo;
    return new Promise((resolve, reject) => {
      request({ host: '127.0.0.1', port, path, method, headers }, (response) => {
        const chunks: Buffer[] = [];
        response.on('data', (chunk: Buffer) => chunks.push(chunk));
        response.on('end', () => {
          resolve({
            status: response.statusCode ?? 0,
            headers: response.headers,
            body: Buffer.concat(chunks).toString('utf8'),
          });
        });
      })
        .on('error', reject)
        .end();
    });
  }

  const nonceOf = (answer: Answer): string =>
    NONCE.exec(String(answer.headers['content-security-policy']))?.[1] ?? 'none';

  it.each([
    ['/send', 200],
    ['/stream', 404],
    ['/head-object', 201],
    ['/head-array', 200],
    ['/stored.html', 200],
  ])('gives the page of %s the nonce of its policy', async (path, status) => {
    const answer = await ask(path);

    expect(answer.status).toBe(status);
    expect(answer.body).toBe(PAGE.replace(PLACEHOLDER, nonceOf(answer)));
    expect(answer.headers['content-length']).toBe(String(Buffer.byteLength(answer.body)));
    expect(answer.headers['cache-control']).toBe('private, no-cache');
    expect(answer.headers['reporting-endpoints']).toBe('csp="/csp-report"');
    expect(answer.headers).not.toHaveProperty('etag');
    expect(answer.headers).not.toHaveProperty('last-modified');
    expect(answer.headers).not.toHaveProperty('accept-ranges');
  });

  it('draws another nonce for each request', async () => {
    const [first, second] = await Promise.all([ask('/send'), ask('/send')]);

    expect(nonceOf(first)).not.toBe(nonceOf(second));
  });

  it('names the policy of the route', async () => {
    const answer = await ask('/registro');

    expect(answer.headers['content-security-policy']).toContain('challenges.cloudflare.com');
  });

  it('sends the policy without a body to a HEAD request', async () => {
    const answer = await ask('/stored.html', 'HEAD');

    expect(nonceOf(answer)).not.toBe('none');
    expect(answer.headers).not.toHaveProperty('content-length');
    expect(answer.body).toBe('');
  });

  it('answers the whole page to a conditional or partial request', async () => {
    const answer = await ask('/stored.html', 'GET', {
      'if-modified-since': new Date(Date.now() + 60_000).toUTCString(),
      range: 'bytes=0-10',
    });

    expect(answer.status).toBe(200);
    expect(answer.body).toContain('Umbra');
  });

  it('keeps the validators of files that are not pages', async () => {
    const headers = { 'if-none-match': '"x"' };

    expect((await ask('/validators', 'GET', headers)).body).toBe('{"match":null}');
    expect((await ask('/validators.js', 'GET', headers)).body).toBe('{"match":"\\"x\\""}');
  });

  it.each(['/data', '/plain.txt'])('does not touch %s', async (path) => {
    const answer = await ask(path);

    expect(answer.body).toContain(PLACEHOLDER);
    expect(answer.headers).not.toHaveProperty('content-security-policy');
  });

  it.each([
    [true, 1],
    [false, 0],
  ])('stamps the dev client only in development (%s)', async (development, stamped) => {
    const app = express();
    app.use(htmlPolicy({ placeholder: PLACEHOLDER, development }));
    app.get('/', (_request, response) => {
      response.send('<script type="module" src="/@vite/client"></script>');
    });
    const other = await new Promise<Server>((resolve) => {
      const listening: Server = app.listen(0, '127.0.0.1', () => {
        resolve(listening);
      });
    });
    const { port } = other.address() as AddressInfo;

    const body = await (await fetch(`http://127.0.0.1:${String(port)}/`)).text();
    other.close();

    expect(body.match(/ nonce="/g) ?? []).toHaveLength(stamped);
  });

  it('cuts with a 500 a page that still holds the placeholder', async () => {
    const answer = await ask('/other-case');

    expect(answer.status).toBe(500);
    expect(answer.body).not.toContain(PLACEHOLDER.toUpperCase());
    expect(nonceOf(answer)).not.toBe('none');
    expect(logged).toEqual(['The nonce placeholder survived in the answer to /other-case']);
  });
});
