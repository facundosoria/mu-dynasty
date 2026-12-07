// @vitest-environment node
import express from 'express';
import type { Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { cspReport, DEFAULT_SAMPLE_RATE, parseViolations, sampleRateFrom } from './csp-report';

const LEGACY = {
  'csp-report': {
    'effective-directive': 'script-src-elem',
    'blocked-uri': 'https://user:secret@evil.example/a.js?token=1#x',
    'document-uri': 'https://mu.example/registro?email=a@b.c',
    'script-sample': 'password',
    referrer: 'https://mu.example/',
  },
};
const MODERN = {
  type: 'csp-violation',
  url: 'https://mu.example/ranking?name=x',
  user_agent: 'Browser',
  body: { effectiveDirective: 'img-src', blockedURL: 'data:image/png;base64,AAAA', sample: 'x' },
};

describe('parseViolations', () => {
  it('reads the older document without personal data or samples', () => {
    expect(parseViolations(LEGACY)).toEqual([
      { directive: 'script-src-elem', blocked: 'https://evil.example/a.js', route: '/registro' },
    ]);
  });

  it('reads the Reporting API and keeps only the scheme of a data address', () => {
    expect(parseViolations([MODERN])).toEqual([
      { directive: 'img-src', blocked: 'data:', route: '/ranking' },
    ]);
  });

  it('keeps the keywords and takes the first word of an old directive', () => {
    const report = {
      'csp-report': { 'violated-directive': "style-src 'self'", 'blocked-uri': 'inline' },
    };

    expect(parseViolations(report)).toEqual([
      { directive: 'style-src', blocked: 'inline', route: 'unknown' },
    ]);
  });

  it('prefers the document address of the body and drops what it cannot read', () => {
    const report = {
      ...MODERN,
      body: { ...MODERN.body, documentURL: 'https://mu.example/wiki', blockedURL: 'not an url' },
    };

    expect(parseViolations([report])[0]).toMatchObject({ blocked: 'unknown', route: '/wiki' });
  });

  it.each([
    undefined,
    'text',
    {},
    [{ type: 'deprecation', body: {} }],
    [{ type: 'csp-violation' }],
    { 'csp-report': { 'effective-directive': 'a b<script>'.repeat(9).replaceAll(' ', '') } },
    { 'csp-report': { 'effective-directive': '"}\n' } },
  ])('finds nothing in %j', (body) => {
    expect(parseViolations(body)).toEqual([]);
  });

  it('reads at most ten violations of a request', () => {
    expect(parseViolations(Array.from({ length: 50 }, () => MODERN))).toHaveLength(10);
  });
});

describe('sampleRateFrom', () => {
  it.each([
    ['0', 0],
    ['0.5', 0.5],
    ['1', 1],
    [undefined, DEFAULT_SAMPLE_RATE],
    ['', DEFAULT_SAMPLE_RATE],
    ['2', DEFAULT_SAMPLE_RATE],
    ['-1', DEFAULT_SAMPLE_RATE],
    ['all', DEFAULT_SAMPLE_RATE],
  ])('reads %s as %s', (value, rate) => {
    expect(sampleRateFrom(value)).toBe(rate);
  });
});

describe('cspReport', () => {
  const lines: string[] = [];
  let draw = 0;
  let server: Server;

  beforeAll(async () => {
    const app = express();
    app.use(cspReport({ sampleRate: 0.5, random: () => draw, log: (line) => lines.push(line) }));
    await new Promise<void>((resolve) => {
      server = app.listen(0, '127.0.0.1', () => {
        resolve();
      });
    });
  });

  afterAll(() => {
    server.close();
  });

  beforeEach(() => {
    lines.length = 0;
    draw = 0;
  });

  async function post(type: string, body: string): Promise<number> {
    const { port } = server.address() as AddressInfo;
    const response = await fetch(`http://127.0.0.1:${String(port)}/csp-report`, {
      method: 'POST',
      headers: { 'content-type': type },
      body,
    });
    return response.status;
  }

  it.each([
    ['application/csp-report', LEGACY],
    ['application/reports+json', [MODERN]],
  ])('logs a sampled %s as a security event and answers 204', async (type, body) => {
    expect(await post(type, JSON.stringify(body))).toBe(204);

    expect(lines).toHaveLength(1);
    expect(JSON.parse(lines[0] ?? '')).toMatchObject({
      'event.category': 'security',
      event: 'csp.violation',
    });
    expect(lines[0]).not.toMatch(/secret|token|email|password|Browser|base64/);
  });

  it('logs nothing of what falls outside the sample', async () => {
    draw = 0.9;

    expect(await post('application/csp-report', JSON.stringify(LEGACY))).toBe(204);
    expect(lines).toEqual([]);
  });

  it.each([
    ['application/csp-report', '{not json'],
    ['application/csp-report', JSON.stringify({ x: 'a'.repeat(20_000) })],
    ['text/plain', 'hello'],
  ])('answers 204 to a %s it cannot use', async (type, body) => {
    expect(await post(type, body)).toBe(204);
    expect(lines).toEqual([]);
  });
});
