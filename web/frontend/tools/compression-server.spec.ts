import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { createServer, type Server } from 'node:http';
import { connect, type IncomingHttpHeaders } from 'node:http2';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';
import { getCertificate } from '@vitejs/plugin-basic-ssl';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { createCompressionServer } from './compression-server';

const PAGE = '<!doctype html><p>' + 'mu '.repeat(500);

function listen(server: { listen(port: number, done: () => void): unknown; address(): unknown }) {
  return new Promise<number>((resolve) => {
    server.listen(0, () => {
      resolve((server.address() as AddressInfo).port);
    });
  });
}

describe('the proxy lighthouse measures through', () => {
  const certificates = mkdtempSync(join(tmpdir(), 'mu-proxy-'));
  const seen: (string | undefined)[] = [];
  let upstream: Server;
  let proxy: ReturnType<typeof createCompressionServer>;
  let origin = '';

  beforeAll(async () => {
    upstream = createServer((incoming, outgoing) => {
      seen.push(incoming.headers.host);
      const type = incoming.url === '/image' ? 'image/avif' : 'text/html';
      outgoing.writeHead(200, { 'content-type': type, connection: 'keep-alive' });
      outgoing.end(PAGE);
    });
    const pem = await getCertificate(certificates, 'localhost', ['localhost']);
    proxy = createCompressionServer(await listen(upstream), pem);
    origin = `https://localhost:${String(await listen(proxy))}`;
  });

  afterAll(() => {
    proxy.close();
    upstream.close();
    rmSync(certificates, { recursive: true, force: true });
  });

  function ask(path: string): Promise<{ headers: IncomingHttpHeaders; body: Buffer }> {
    const session = connect(origin, { rejectUnauthorized: false });
    return new Promise((resolve, reject) => {
      const stream = session.request({ ':path': path, 'accept-encoding': 'gzip' });
      const parts: Buffer[] = [];
      let headers: IncomingHttpHeaders = {};
      session.on('error', reject);
      stream.on('error', reject);
      stream.on('response', (received) => (headers = received));
      stream.on('data', (part: Buffer) => parts.push(part));
      stream.on('end', () => {
        session.close();
        resolve({ headers, body: Buffer.concat(parts) });
      });
    });
  }

  it('answers over HTTP/2 with the page compressed, under the name it was asked by', async () => {
    const { headers, body } = await ask('/');

    expect(headers[':status']).toBe(200);
    expect(headers['content-encoding']).toBe('gzip');
    expect(gunzipSync(body).toString()).toBe(PAGE);
    expect(seen.at(-1)).toBe(new URL(origin).host);
  });

  it('leaves what is compressed already as it comes', async () => {
    const { headers, body } = await ask('/image');

    expect(headers['content-encoding']).toBeUndefined();
    expect(body.toString()).toBe(PAGE);
  });

  it('is what lighthouse is pointed at, with its throwaway certificate accepted', () => {
    const { ci } = JSON.parse(readFileSync('lighthouserc.json', 'utf8')) as {
      ci: { collect: { url: string[]; settings: { chromeFlags: string } } };
    };

    expect(ci.collect.url).toEqual(['https://localhost:4001/']);
    expect(ci.collect.settings.chromeFlags).toContain('--ignore-certificate-errors');
  });
});
