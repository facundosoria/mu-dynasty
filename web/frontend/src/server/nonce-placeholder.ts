import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { PLACEHOLDER_FILE } from './nonce-token';

/** At least the 32 random bytes of the generator, in a URL safe alphabet. */
const VALID_PLACEHOLDER = /^[\w-]{43,}$/;

/** There is no mode without a policy: a server without its placeholder does not start. */
export function readPlaceholder(serverFolder: string): string {
  const file = join(serverFolder, PLACEHOLDER_FILE);
  const placeholder = readFileSync(file, 'utf8').trim();
  if (!VALID_PLACEHOLDER.test(placeholder)) {
    throw new Error(`${file} does not hold a nonce placeholder`);
  }
  return placeholder;
}
