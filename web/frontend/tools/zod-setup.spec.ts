import { readFileSync, readdirSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { describe, expect, it } from 'vitest';

const APP = fileURLToPath(new URL('../src/app', import.meta.url));
const SCHEMAS = join(APP, 'data-access/generated/schemas');
const SETUP = "import './zod-without-eval';";

const sources = (folder: string): string[] =>
  readdirSync(folder, { recursive: true, encoding: 'utf8' })
    .filter((file) => file.endsWith('.ts') && !/\.(spec|testing)\.ts$/.test(file))
    .map((file) => join(folder, file));

const read = (file: string): string => readFileSync(file, 'utf8');

const schemaNames = new Set(
  sources(SCHEMAS).flatMap((file) =>
    Array.from(read(file).matchAll(/^export const ([A-Z]\w+)\b/gm), (found) => found[1]),
  ),
);

/** The files outside the data layer that import a schema to use it, not just its type. */
function buildingSchemas(): string[] {
  return sources(APP)
    .map((file) => relative(APP, file).split(sep).join('/'))
    .filter((file) => !file.startsWith('data-access/'))
    .filter((file) =>
      Array.from(
        read(join(APP, file)).matchAll(/^import \{([^}]+)\} from '@data-access\/[a-z-]+';/gm),
      ).some(([, names = '']) => names.split(',').some((name) => schemaNames.has(name.trim()))),
    );
}

/**
 * Zod tries `new Function` unless it is told not to before the first schema is built, and the
 * policy of the site reports the attempt (features/register/zod-without-eval.ts).
 */
describe('zod without eval', () => {
  const files = buildingSchemas();

  it('finds the screens that build schemas', () => {
    expect(files).toContain('features/register/register.form.ts');
  });

  it.each(files)('is set up by the routes that lead to %s', (file) => {
    const [layer, feature = ''] = file.split('/');

    expect(layer).toBe('features');
    const routes = read(join(APP, 'features', feature, `${feature}.routes.ts`));
    const first = routes.split('\n').find((line) => line.startsWith('import '));
    expect(first?.trim()).toBe(SETUP);
  });
});
