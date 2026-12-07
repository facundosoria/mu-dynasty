import type { APIResponse } from '@playwright/test';
import { expect, test } from '../fixtures/scenario';
import { behindProxy, nonceOf } from './site';

/**
 * The table of 06-seguridad.md, section 6. The Node server sets what depends on the render;
 * nginx sets the rest, only in the compose: neither repeats a header of the other.
 */
const TURNSTILE = 'https://challenges.cloudflare.com';

/** Written out, apart from `server/csp.ts`; the mock build leaves the upgrade out. */
function expectedPolicy(nonce: string, turnstile: boolean): string {
  return [
    "default-src 'none'",
    `script-src 'nonce-${nonce}' 'strict-dynamic'${turnstile ? ` ${TURNSTILE}` : ''}`,
    `style-src-elem 'self' 'nonce-${nonce}'`,
    "style-src-attr 'none'",
    "img-src 'self' data:",
    "font-src 'self'",
    "connect-src 'self'",
    "manifest-src 'self'",
    "worker-src 'none'",
    `frame-src ${turnstile ? TURNSTILE : "'none'"}`,
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
    "require-trusted-types-for 'script'",
    'trusted-types angular angular#bundler mu-script-url',
    'report-to csp',
  ].join('; ');
}

const EDGE_HEADERS: Readonly<Record<string, string>> = {
  'x-content-type-options': 'nosniff',
  'x-frame-options': 'DENY',
  'permissions-policy':
    'accelerometer=(), autoplay=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=(), browsing-topics=()',
  'cross-origin-opener-policy': 'same-origin',
  'x-dns-prefetch-control': 'off',
};
/** The API sets these two by itself (Spring Security, Stage B). */
const EDGE_PAGE_HEADERS: Readonly<Record<string, string>> = {
  'referrer-policy': 'strict-origin-when-cross-origin',
  'cross-origin-resource-policy': 'same-origin',
};
const NEVER = [
  'x-powered-by',
  'set-cookie',
  'cross-origin-embedder-policy',
  'access-control-allow-origin',
  // Defined and commented out in nginx until the site has TLS (Fase 8).
  'strict-transport-security',
];

const HASHED = 'public, max-age=31536000, immutable';

/** Every value a header arrived with: a repeated header shows twice. */
function valuesOf(response: APIResponse, name: string): string[] {
  return response
    .headersArray()
    .filter((header) => header.name.toLowerCase() === name)
    .map((header) => header.value);
}

function expectEdge(response: APIResponse, headers: Readonly<Record<string, string>>): void {
  for (const [name, value] of Object.entries(headers)) {
    expect(valuesOf(response, name), name).toEqual(behindProxy() ? [value] : []);
  }
}

function expectCommon(response: APIResponse, never: readonly string[] = NEVER): void {
  for (const name of never) expect(valuesOf(response, name), name).toEqual([]);
  // `server_tokens off` leaves the name of the server, without its version.
  expect(valuesOf(response, 'server')).toEqual(behindProxy() ? ['nginx'] : []);
  expectEdge(response, EDGE_HEADERS);
}

test.describe('headers @w1c', () => {
  for (const [path, status] of [
    ['/', 200],
    ['/registro', 200],
    ['/wiki', 200],
    ['/index.csr.html', 200],
    ['/no-existe', 404],
  ] as const) {
    test(`sends each header of a page once on ${path}`, async ({ request }) => {
      const response = await request.get(path);
      const [policy = ''] = valuesOf(response, 'content-security-policy');
      const expected = expectedPolicy(nonceOf(policy), path === '/registro');

      expect(response.status()).toBe(status);
      expect(valuesOf(response, 'content-security-policy')).toEqual([expected]);
      expect(valuesOf(response, 'reporting-endpoints')).toEqual(['csp="/csp-report"']);
      expect(valuesOf(response, 'cache-control')).toEqual(['private, no-cache']);
      expectCommon(response);
      expectEdge(response, EDGE_PAGE_HEADERS);
    });
  }

  test('caches the files with a hash in their name for ever', async ({ request }) => {
    const html = await (await request.get('/')).text();
    const files = [/main-[\w-]{8}\.js/, /styles-[\w-]{8}\.css/, /chunk-[\w-]{8}\.js/].map(
      (name) => name.exec(html)?.[0] ?? 'missing',
    );

    for (const file of files) {
      const response = await request.get(`/${file}`);

      expect(response.status(), file).toBe(200);
      expect(valuesOf(response, 'cache-control'), file).toEqual([HASHED]);
      expect(valuesOf(response, 'content-security-policy')).toEqual([]);
      expectCommon(response);
      expectEdge(response, EDGE_PAGE_HEADERS);
    }
  });

  test('caches the index of the search for ever and revalidates its manifest', async ({
    request,
  }) => {
    const manifest = await request.get('/search/manifest.json');
    const { index } = (await manifest.json()) as { index: string };
    const response = await request.get(`/search/${index}`);

    expect(valuesOf(manifest, 'cache-control')).toEqual(['no-cache']);
    expect(response.status()).toBe(200);
    expect(valuesOf(response, 'cache-control')).toEqual([HASHED]);
    for (const answer of [manifest, response]) {
      expectCommon(answer);
      expectEdge(answer, EDGE_PAGE_HEADERS);
    }
  });

  test('adds no header of its own to an answer of the API', async ({ request }) => {
    const response = await request.get('/api/launch');

    expect(response.status()).toBe(200);
    // Without nginx the answer is the one of the mock server, passed on as it came.
    const fromMock = behindProxy() ? [] : ['x-powered-by'];
    expectCommon(
      response,
      NEVER.filter((name) => !fromMock.includes(name)),
    );
    expect(valuesOf(response, 'referrer-policy')).toEqual([]);
    expect(valuesOf(response, 'cross-origin-resource-policy')).toEqual([]);
    expect(valuesOf(response, 'content-security-policy')).toEqual([]);
    expect(valuesOf(response, 'cache-control')).toHaveLength(1);
  });

  test('publishes a security contact that has not expired', async ({ request }) => {
    const response = await request.get('/.well-known/security.txt');
    const text = await response.text();
    const expires = Date.parse(/^Expires: (.+)$/m.exec(text)?.[1]?.trim() ?? '');

    expect(response.status()).toBe(200);
    expect(response.headers()['content-type']).toContain('text/plain');
    expect(text).toMatch(/^Contact: mailto:security@/m);
    // 06-seguridad.md, section 15: renewed before the last thirty days.
    expect(expires - Date.now()).toBeGreaterThan(30 * 86_400_000);
    expectCommon(response);
  });

  test('can be installed, without a service worker', async ({ request }) => {
    const response = await request.get('/manifest.webmanifest');
    const manifest = (await response.json()) as { icons: { src: string }[] };

    expect(response.headers()['content-type']).toContain('application/manifest+json');
    for (const { src } of manifest.icons) expect((await request.get(src)).status(), src).toBe(200);
    expect((await request.get('/ngsw-worker.js')).status()).toBe(404);
    expect((await request.get('/robots.txt')).status()).toBe(200);
  });
});
