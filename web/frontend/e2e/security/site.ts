import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

/** Every kind of answer that is a page: rendered, prerendered, client rendered and 404. */
export const ROUTES = [
  '/',
  '/informacion',
  '/noticias',
  '/noticias/anunciamos-la-gran-apertura',
  '/ranking',
  '/descargas',
  '/registro',
  '/acceder',
  '/legal/terminos',
  '/legal/privacidad',
  '/legal/reglas',
  '/wiki',
  '/wiki/items/dragon-armor-8-1',
  '/wiki/sets',
  '/wiki/sets/dragon',
  '/wiki/ancient',
  '/wiki/refinamiento',
  '/_kit',
  '/index.csr.html',
  '/no-existe',
] as const;

/** The pages the build writes to disk. */
export const PRERENDERED = ['/wiki', '/wiki/sets', '/wiki/ancient', '/wiki/refinamiento'] as const;

/** Whether the tests run against the compose, with nginx in front (playwright.compose.config). */
export const behindProxy = (): boolean => process.env['MU_BEHIND_PROXY'] === '1';

export function nonceOf(policy: string | undefined): string {
  const nonce = /'nonce-([A-Za-z0-9+/]{22}==)'/.exec(policy ?? '')?.[1];
  if (!nonce) throw new Error(`The policy names no nonce: ${String(policy)}`);
  return nonce;
}

/** The placeholder of the local build; the one inside a container cannot be read from here. */
export function localPlaceholder(): string | null {
  const file = join(import.meta.dirname, '../../dist/frontend/server/nonce-placeholder');
  return existsSync(file) ? readFileSync(file, 'utf8').trim() : null;
}
