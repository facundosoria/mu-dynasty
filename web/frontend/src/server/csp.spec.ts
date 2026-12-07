// @vitest-environment node
import { applyNonce, buildCsp, createNonce, stampDevClient, stampModulePreloads } from './csp';

const PLACEHOLDER = 'pl4ceholder-of-the-build_0123456789abcdefgh';

describe('createNonce', () => {
  it('holds 16 random bytes in base64', () => {
    const nonce = createNonce();

    expect(nonce).toMatch(/^[A-Za-z0-9+/]{22}==$/);
    expect(Buffer.from(nonce, 'base64')).toHaveLength(16);
  });

  it('never repeats in a thousand calls', () => {
    const nonces = new Set(Array.from({ length: 1000 }, createNonce));

    expect(nonces.size).toBe(1000);
  });
});

describe('applyNonce', () => {
  it('replaces every appearance of the placeholder', () => {
    const html = `<style nonce="${PLACEHOLDER}"></style><p>${PLACEHOLDER}</p>`;

    expect(applyNonce(html, PLACEHOLDER, 'abc')).toBe('<style nonce="abc"></style><p>abc</p>');
  });

  it('leaves HTML without the placeholder as it is', () => {
    const html = '<script>alert(1)</script><p>$& $1</p>';

    expect(applyNonce(html, PLACEHOLDER, 'abc')).toBe(html);
  });

  it('writes the nonce literally', () => {
    expect(applyNonce(PLACEHOLDER, PLACEHOLDER, '$&')).toBe('$&');
  });
});

describe('stampModulePreloads', () => {
  it('gives the preload links of the build the nonce', () => {
    expect(stampModulePreloads('<link rel="modulepreload" href="chunk-Ab_1-x.js">', 'n')).toBe(
      '<link rel="modulepreload" href="chunk-Ab_1-x.js" nonce="n">',
    );
  });

  it.each([
    '<link rel="modulepreload" href="https://evil.example/chunk-1.js">',
    '<link rel="modulepreload" href="//evil.example/chunk-1.js">',
    '<link rel="modulepreload" href="/evil/chunk-1.js">',
    '<link rel="modulepreload" href="evil.js">',
    '<script src="chunk-1.js"></script>',
    '&lt;link rel="modulepreload" href="chunk-1.js"&gt;',
  ])('leaves %s alone', (html) => {
    expect(stampModulePreloads(html, 'n')).toBe(html);
  });
});

describe('stampDevClient', () => {
  it('gives the reload client of the dev server the nonce', () => {
    expect(stampDevClient('<script type="module" src="/@vite/client"></script>', 'n')).toBe(
      '<script type="module" src="/@vite/client" nonce="n"></script>',
    );
  });

  it('leaves any other script alone', () => {
    const html = '<script type="module" src="/@vite/other"></script>';

    expect(stampDevClient(html, 'n')).toBe(html);
  });
});

describe('buildCsp', () => {
  it('writes the policy of every route', () => {
    expect(buildCsp('N', '/')).toMatchInlineSnapshot(
      `"default-src 'none'; script-src 'nonce-N' 'strict-dynamic'; style-src-elem 'self' 'nonce-N'; style-src-attr 'none'; img-src 'self' data:; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; upgrade-insecure-requests; require-trusted-types-for 'script'; trusted-types angular angular#bundler mu-script-url; report-to csp"`,
    );
  });

  it('lets Turnstile in only on the register page', () => {
    expect(buildCsp('N', '/registro')).toMatchInlineSnapshot(
      `"default-src 'none'; script-src 'nonce-N' 'strict-dynamic' https://challenges.cloudflare.com; style-src-elem 'self' 'nonce-N'; style-src-attr 'none'; img-src 'self' data:; font-src 'self'; connect-src 'self'; manifest-src 'self'; worker-src 'none'; frame-src https://challenges.cloudflare.com; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; upgrade-insecure-requests; require-trusted-types-for 'script'; trusted-types angular angular#bundler mu-script-url; report-to csp"`,
    );
  });

  it.each(['/registro/', '/registro/listo'])('treats %s as the register page', (route) => {
    expect(buildCsp('N', route)).toBe(buildCsp('N', '/registro'));
  });

  it.each(['/', '/registros', '/noticias/registro'])('keeps Turnstile out of %s', (route) => {
    expect(buildCsp('N', route)).not.toContain('challenges.cloudflare.com');
  });

  it('adds only the web socket of the dev server in development', () => {
    expect(buildCsp('N', '/', { development: true })).toBe(
      buildCsp('N', '/').replace("connect-src 'self'", "connect-src 'self' ws:"),
    );
  });

  it.each(['/', '/registro'])('upgrades insecure requests of %s on the real site', (route) => {
    expect(buildCsp('N', route)).toContain('; upgrade-insecure-requests; ');
    expect(buildCsp('N', route, { plainHttp: false })).toBe(buildCsp('N', route));
  });

  it('leaves only the upgrade out of the mock build, served over plain HTTP', () => {
    expect(buildCsp('N', '/', { plainHttp: true })).toBe(
      buildCsp('N', '/').replace(' upgrade-insecure-requests;', ''),
    );
  });

  it('accepts only a base of its own origin', () => {
    expect(buildCsp('N', '/')).toContain("; base-uri 'self'; ");
  });

  it('never allows inline or evaluated scripts', () => {
    expect(buildCsp('N', '/registro')).not.toMatch(/unsafe-(inline|eval|hashes)/);
  });
});
