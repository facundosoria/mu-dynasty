import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';

const frontend = join(import.meta.dirname, '..');
const read = (path: string): string => readFileSync(join(frontend, path), 'utf8');

interface Workspace {
  projects: {
    frontend: {
      architect: {
        build: {
          configurations: {
            production: {
              tsConfig: string;
              fileReplacements: { replace: string; with: string }[];
            };
          };
        };
      };
    };
  };
}

describe('production build', () => {
  const { production } = (JSON.parse(read('angular.json')) as Workspace).projects.frontend.architect
    .build.configurations;

  it('replaces the doors into the development tools', () => {
    expect(production.fileReplacements.map((entry) => entry.replace)).toEqual([
      'src/app/dev/index.ts',
      'src/app/dev.routes.ts',
    ]);
  });

  it('compiles only what the entry points reach', () => {
    expect(production.tsConfig).toBe('tsconfig.production.json');
    expect(read(production.tsConfig)).not.toContain('src/**/*.ts');
  });

  it.each(production.fileReplacements)('gives the same exports in $with', (entry) => {
    const exports = (path: string): string[] =>
      [...read(path).matchAll(/^export const (\w+)/gm)].map((match) => match[1] ?? '');

    expect(exports(entry.with)).toEqual(exports(entry.replace));
  });
});
