import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

/**
 * Folders that a bundle may drop whatever it does not use. Without the declaration, Zod, the
 * dialog and the overlay of the CDK get into the initial bundle and only Lighthouse notices.
 */
const DECLARED = ['data-access', 'shared/ui/dialog', 'shared/ui/toast'];

describe('side effect free folders', () => {
  it.each(DECLARED)('%s declares that importing it does nothing', (folder) => {
    const file = fileURLToPath(new URL(`../src/app/${folder}/package.json`, import.meta.url));

    expect(JSON.parse(readFileSync(file, 'utf8'))).toMatchObject({ sideEffects: false });
  });
});
