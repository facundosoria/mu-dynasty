import { randomBytes } from 'node:crypto';
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, relative } from 'node:path';
import { NONCE_TOKEN, PLACEHOLDER_FILE } from './nonce-token';

const PLACEHOLDER_BYTES = 32;
const TEXT_FILE = /\.(?:html|m?js|json)$/;

export function drawPlaceholder(): string {
  return randomBytes(PLACEHOLDER_BYTES).toString('base64url');
}

/** Replaces the token in the whole build output; returns the files that held it. */
export function stampPlaceholder(dist: string, placeholder = drawPlaceholder()): string[] {
  const changed: string[] = [];
  for (const entry of readdirSync(dist, { recursive: true, withFileTypes: true })) {
    if (!entry.isFile() || !TEXT_FILE.test(entry.name)) continue;
    const file = join(entry.parentPath, entry.name);
    const text = readFileSync(file, 'utf8');
    if (!text.includes(NONCE_TOKEN)) continue;
    const path = relative(dist, file).replaceAll('\\', '/');
    // The placeholder is a secret of the server: no script of the browser may carry it.
    if (path.startsWith('browser/') && !path.endsWith('.html')) {
      throw new Error(`The nonce token reached the browser bundle: ${path}`);
    }
    writeFileSync(file, text.replaceAll(NONCE_TOKEN, placeholder));
    changed.push(path);
  }
  if (!changed.includes('server/index.server.html')) {
    throw new Error('The server page has no nonce token: check ngCspNonce in src/index.html');
  }
  writeFileSync(join(dist, 'server', PLACEHOLDER_FILE), placeholder);
  return changed.sort();
}
