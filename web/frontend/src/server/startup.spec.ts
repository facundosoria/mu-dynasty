// @vitest-environment node
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { requireAllowedHosts } from './allowed-hosts';
import { readPlaceholder } from './nonce-placeholder';
import { NONCE_TOKEN } from './nonce-token';
import { drawPlaceholder, stampPlaceholder } from './stamp-placeholder';

describe('requireAllowedHosts', () => {
  it.each(['mu.example', 'mu.example, *.mu.example'])('accepts %s', (value) => {
    expect(() => {
      requireAllowedHosts(value);
    }).not.toThrow();
  });

  it.each([undefined, '', ' , ', '*', 'mu.example,*'])('refuses %s', (value) => {
    expect(() => {
      requireAllowedHosts(value);
    }).toThrow('NG_ALLOWED_HOSTS');
  });
});

describe('the nonce placeholder', () => {
  let dist: string;

  const write = (path: string, text: string): void => {
    writeFileSync(join(dist, path), text);
  };
  const read = (path: string): string => readFileSync(join(dist, path), 'utf8');

  beforeEach(() => {
    dist = mkdtempSync(join(tmpdir(), 'mu-dist-'));
    mkdirSync(join(dist, 'server'));
    mkdirSync(join(dist, 'browser'));
  });

  afterEach(() => {
    rmSync(dist, { recursive: true, force: true });
  });

  it('is the token index.html builds with', () => {
    // The unit test builder runs from the folder of the project.
    expect(readFileSync(join(process.cwd(), 'src/index.html'), 'utf8')).toContain(
      `ngCspNonce="${NONCE_TOKEN}"`,
    );
  });

  it('is 32 random bytes with the length of the token', () => {
    const placeholder = drawPlaceholder();

    expect(Buffer.from(placeholder, 'base64url')).toHaveLength(32);
    expect(placeholder).toHaveLength(NONCE_TOKEN.length);
    expect(drawPlaceholder()).not.toBe(placeholder);
  });

  it('replaces the token everywhere and is read back by the server', () => {
    write('server/index.server.html', `<a n="${NONCE_TOKEN}" m="${NONCE_TOKEN}">`);
    write('server/main.server.mjs', `const n = '${NONCE_TOKEN}';`);
    write('server/other.mjs', 'const n = 1;');
    write('browser/index.csr.html', NONCE_TOKEN);

    const changed = stampPlaceholder(dist);
    const placeholder = readPlaceholder(join(dist, 'server'));

    expect(changed).toEqual([
      'browser/index.csr.html',
      'server/index.server.html',
      'server/main.server.mjs',
    ]);
    expect(read('server/index.server.html')).toBe(`<a n="${placeholder}" m="${placeholder}">`);
    expect(read('browser/index.csr.html')).toBe(placeholder);
  });

  it('refuses a build whose page carries no token', () => {
    write('server/index.server.html', '<mu-root></mu-root>');

    expect(() => stampPlaceholder(dist)).toThrow('ngCspNonce');
  });

  it('refuses a browser script that carries the token', () => {
    write('browser/main.js', NONCE_TOKEN);

    expect(() => stampPlaceholder(dist)).toThrow('browser/main.js');
  });

  it('stops the server when the file is missing or holds something else', () => {
    expect(() => readPlaceholder(join(dist, 'server'))).toThrow('nonce-placeholder');

    write('server/nonce-placeholder', 'short');

    expect(() => readPlaceholder(join(dist, 'server'))).toThrow('does not hold');
  });
});
