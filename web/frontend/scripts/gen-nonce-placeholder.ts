// Runs after every build: draws the nonce placeholder of this build, writes it over the token
// Angular rendered with and leaves it in `dist/frontend/server/nonce-placeholder`.
import { join } from 'node:path';
import { stampPlaceholder } from '../src/server/stamp-placeholder';

const changed = stampPlaceholder(join(import.meta.dirname, '../dist/frontend'));
console.log(`Nonce placeholder written to ${String(changed.length)} files`);
