import { spawnSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { afterAll, describe, expect, it } from 'vitest';
import {
  INITIAL_LIMIT_BYTES,
  LAZY_CHUNK_LIMIT_BYTES,
  lazyChunks,
  measureInitial,
  measureLazyChunks,
  overBudget,
  strayInInitial,
  type BuildStats,
} from './chunk-budgets';

const staticImport = (path: string) => ({ path, kind: 'import-statement' });
const dynamicImport = (path: string) => ({ path, kind: 'dynamic-import' });

const STATS: BuildStats = {
  outputs: {
    'main.js': {
      entryPoint: 'src/main.ts',
      imports: [staticImport('shared.js'), dynamicImport('news.js')],
    },
    'polyfills.js': { entryPoint: 'angular:polyfills:angular:polyfills', imports: [] },
    'shared.js': { imports: [staticImport('deeper.js')] },
    'deeper.js': { imports: [staticImport('shared.js')] },
    'news.js': {
      entryPoint: 'src/app/features/news/news.routes.ts',
      imports: [staticImport('shared.js'), staticImport('news-shared.js')],
    },
    'news-shared.js': { imports: [] },
    'styles.css': { entryPoint: 'angular:styles/global:styles', imports: [] },
  },
};

describe('lazyChunks', () => {
  it('leaves out the entry points and what they import statically', () => {
    expect(lazyChunks(STATS)).toEqual(['news.js', 'news-shared.js']);
  });

  it('refuses stats without the application entry point', () => {
    expect(() => lazyChunks({ outputs: {} })).toThrow('src/main.ts');
  });
});

describe('measureLazyChunks', () => {
  it('measures compressed bytes, largest first', () => {
    const [largest, smallest] = measureLazyChunks(STATS, (file) =>
      file === 'news.js' ? new Uint8Array(100_000) : randomBytes(1000),
    );

    expect(largest?.file).toBe('news-shared.js');
    expect(smallest?.file).toBe('news.js');
    expect(smallest?.gzipBytes).toBeLessThan(1000);
  });
});

describe('overBudget', () => {
  it('accepts a chunk of exactly the limit and rejects one byte more', () => {
    const fits = { file: 'fits.js', gzipBytes: LAZY_CHUNK_LIMIT_BYTES };
    const exceeds = { file: 'exceeds.js', gzipBytes: LAZY_CHUNK_LIMIT_BYTES + 1 };

    expect(overBudget([fits, exceeds])).toEqual([exceeds]);
  });
});

describe('measureInitial', () => {
  it('adds up the compressed scripts of the first download only', () => {
    const read: string[] = [];

    const total = measureInitial(STATS, (file) => {
      read.push(file);
      return randomBytes(1000);
    });

    expect(read.sort()).toEqual(['deeper.js', 'main.js', 'polyfills.js', 'shared.js']);
    expect(total).toBeGreaterThan(4000);
  });
});

describe('strayInInitial', () => {
  const withInputs = (file: string, inputs: Record<string, number>): BuildStats => ({
    outputs: {
      ...STATS.outputs,
      [file]: {
        ...STATS.outputs[file],
        imports: STATS.outputs[file]?.imports ?? [],
        inputs: Object.fromEntries(
          Object.entries(inputs).map(([source, bytesInOutput]) => [source, { bytesInOutput }]),
        ),
      },
    },
  });

  it.each([
    'node_modules/@angular/cdk/fesm2022/_overlay-module-chunk.mjs',
    'node_modules/@angular/cdk/fesm2022/dialog.mjs',
    'node_modules/@angular/cdk/fesm2022/portal.mjs',
    'src/app/shared/ui/drawer/drawer.ts',
    'src/app/shared/ui/dialog/modal-opener.ts',
    'src/app/shared/ui/field/field.ts',
    'src/app/shared/ui/search-input/search-input.ts',
    'node_modules/@angular/cdk/fesm2022/_a11y-module-chunk.mjs',
    'node_modules/@angular/cdk/fesm2022/_focus-monitor-chunk.mjs',
    'src/app/shared/ui/toast/toast-outlet.ts',
    'src/app/shared/ui/back-to-top/back-to-top.ts',
    'src/app/layout/footer/footer.ts',
    'src/app/dev/scenario-panel/scenario-panel.ts',
  ])('finds %s in the first download', (source) => {
    expect(strayInInitial(withInputs('deeper.js', { [source]: 10 }))).toEqual([source]);
  });

  it('lets the light neighbours, what was shaken out and the lazy chunks be', () => {
    const light = withInputs('main.js', {
      'node_modules/@angular/cdk/fesm2022/_style-loader-chunk.mjs': 10,
      'src/app/shared/ui/dialog/modal-state.ts': 10,
      'src/app/shared/ui/field/control-styles.ts': 10,
      'src/app/shared/ui/drawer/drawer.ts': 0,
    });
    const lazy = withInputs('news.js', { 'src/app/shared/ui/drawer/drawer.ts': 10 });

    expect(strayInInitial(light)).toEqual([]);
    expect(strayInInitial(lazy)).toEqual([]);
  });
});

describe('check-chunk-budgets', () => {
  const SCRIPT = fileURLToPath(new URL('./check-chunk-budgets.ts', import.meta.url));
  const folders: string[] = [];

  /** A build folder with the given lazy chunk and first download. */
  function buildWith(news: Uint8Array, main: Uint8Array = randomBytes(10)): string {
    const dist = mkdtempSync(join(tmpdir(), 'mu-budget-'));
    folders.push(dist);
    mkdirSync(join(dist, 'browser'));
    writeFileSync(join(dist, 'browser-stats.json'), JSON.stringify(STATS));
    writeFileSync(join(dist, 'browser', 'news.js'), news);
    writeFileSync(join(dist, 'browser', 'main.js'), main);
    for (const file of ['news-shared.js', 'polyfills.js', 'shared.js', 'deeper.js']) {
      writeFileSync(join(dist, 'browser', file), 'export {};');
    }
    return dist;
  }

  const check = (dist: string) =>
    spawnSync(process.execPath, ['--import', 'tsx', SCRIPT, dist], { encoding: 'utf8' });

  afterAll(() => {
    for (const folder of folders) rmSync(folder, { recursive: true, force: true });
  });

  it('succeeds when every lazy chunk fits', () => {
    const result = check(buildWith(randomBytes(1000)));

    expect(result.status).toBe(0);
    expect(result.stdout).toContain('2 checked, 0 over');
  });

  it('fails when the first download does not fit', () => {
    const result = check(buildWith(randomBytes(10), randomBytes(INITIAL_LIMIT_BYTES + 1000)));

    expect(result.status).toBe(1);
    expect(result.stdout).toContain('Initial scripts');
  });

  it('fails and names the chunk that does not fit', () => {
    const result = check(buildWith(randomBytes(LAZY_CHUNK_LIMIT_BYTES + 1000)));

    expect(result.status).toBe(1);
    expect(result.stderr).toContain('news.js');
  });
});
