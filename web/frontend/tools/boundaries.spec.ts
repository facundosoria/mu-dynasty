import { fileURLToPath } from 'node:url';
import { ESLint } from 'eslint';
import { beforeAll, describe, expect, it } from 'vitest';

const FIXTURES = fileURLToPath(new URL('./boundaries-fixtures', import.meta.url));
const CONFIG = fileURLToPath(new URL('../eslint.config.js', import.meta.url));

/** Each fixture breaks one rule of 02-frontend.md §1; these are the errors it must produce. */
const VIOLATIONS = [
  {
    rule: 'a feature importing another feature',
    file: 'src/app/features/news/feature-imports-feature.ts',
    errors: ['boundaries/dependencies'],
  },
  {
    rule: 'shared/ui importing data-access',
    file: 'src/app/shared/ui/ui-imports-data-access.ts',
    errors: ['boundaries/dependencies'],
  },
  {
    rule: 'widgets importing HttpClient',
    file: 'src/app/widgets/news/widget-imports-http.ts',
    errors: ['no-restricted-imports'],
  },
  {
    rule: 'a deep import into another layer',
    file: 'src/app/features/news/deep-import.ts',
    errors: ['boundaries/dependencies'],
  },
  {
    rule: 'core importing a feature',
    file: 'src/app/core/core-imports-feature.ts',
    errors: ['boundaries/dependencies'],
  },
  {
    rule: 'an import of the generated client from outside data-access',
    file: 'src/app/features/news/imports-generated.ts',
    errors: ['boundaries/dependencies', 'no-restricted-imports'],
  },
];

describe('layer boundaries', () => {
  let results: ESLint.LintResult[] = [];

  beforeAll(async () => {
    const eslint = new ESLint({
      cwd: FIXTURES,
      overrideConfigFile: CONFIG,
      // The plugin resolves its patterns from the root path, not from the ESLint cwd.
      overrideConfig: { settings: { 'boundaries/root-path': FIXTURES } },
    });
    results = await eslint.lintFiles(['src/**/*.ts']);
  });

  const errorsOf = (file: string): string[] => {
    const result = results.find((entry) => entry.filePath.replaceAll('\\', '/').endsWith(file));
    if (!result) throw new Error(`${file} was not linted`);
    return result.messages.map((message) => message.ruleId ?? message.message).sort();
  };

  it.each(VIOLATIONS)('rejects $rule', ({ file, errors }) => {
    expect(errorsOf(file)).toEqual(errors);
  });

  it('accepts the files that respect every boundary', () => {
    const violating = new Set(VIOLATIONS.map(({ file }) => file));
    const clean = results.filter(
      (result) =>
        ![...violating].some((file) => result.filePath.replaceAll('\\', '/').endsWith(file)),
    );

    expect(clean.flatMap((result) => result.messages)).toEqual([]);
  });
});
