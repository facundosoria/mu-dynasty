// Angular budgets measure raw bytes and cannot single out the lazy chunks, so the limit of
// 02-frontend.md §10 (a feature chunk stays under 60 KB compressed) is checked here, and so is
// what the browser downloads before anything else.
import { gzipSync } from 'node:zlib';

export const LAZY_CHUNK_LIMIT_BYTES = 60 * 1024;

/**
 * Tighter than the 170 KB of 02-frontend.md §10, which count the chunks of the first page too.
 * The framework itself grows here with what the screens use of it. The dialog and the overlay of
 * the CDK, which would still fit, are refused by name below. Raise it only with a measure.
 */
export const INITIAL_LIMIT_BYTES = 160 * 1024;

/** What is only needed once the player asks for it, and the barrel that would drag it in. */
const ON_DEMAND = [
  /@angular\/cdk\/fesm2022\/(?:_overlay-module-chunk|dialog|portal)\.mjs$/,
  // The announcer and what its file brings along: fetched when there is something to say.
  /@angular\/cdk\/fesm2022\/(?:_a11y-module-chunk|_focus-monitor-chunk)\.mjs$/,
  // The outlet waits for the first toast, the footer is far below the first screen and the
  // way back up waits for its press.
  /^src\/app\/shared\/ui\/back-to-top\/back-to-top\.ts$/,
  /^src\/app\/shared\/ui\/toast\/toast-outlet\.ts$/,
  /^src\/app\/layout\/footer\/footer\.ts$/,
  // Production has no development tools; a mock build only has them when asked for.
  /^src\/app\/dev\/scenario-panel\//,
  /^src\/app\/shared\/ui\/(?:drawer|search-input)\//,
  /^src\/app\/shared\/ui\/dialog\/(?:modal-opener|modal-styles|mu-dialog)\.ts$/,
  /^src\/app\/shared\/ui\/field\/field\.ts$/,
];

/** The part of the esbuild metafile written by `statsJson` that the check reads. */
export interface BuildStats {
  readonly outputs: Readonly<Record<string, BuildOutput>>;
}

export interface BuildOutput {
  readonly entryPoint?: string;
  readonly imports: readonly { readonly path: string; readonly kind: string }[];
  /** The sources that ended up in the file, and how many bytes of each. */
  readonly inputs?: Readonly<Record<string, { readonly bytesInOutput: number }>>;
}

export interface ChunkSize {
  readonly file: string;
  readonly gzipBytes: number;
}

/** What the browser runs before any navigation. */
const INITIAL_ENTRY_POINTS = /^(src\/main\.ts|angular:polyfills.*)$/;

/** The entry points of the application and everything they import statically. */
function initialFiles({ outputs }: BuildStats): Set<string> {
  const pending = Object.keys(outputs).filter((file) =>
    INITIAL_ENTRY_POINTS.test(outputs[file]?.entryPoint ?? ''),
  );
  if (!pending.some((file) => outputs[file]?.entryPoint === 'src/main.ts')) {
    throw new Error('The build stats have no output for src/main.ts');
  }

  const initial = new Set<string>();
  for (let file = pending.pop(); file !== undefined; file = pending.pop()) {
    if (initial.has(file)) continue;
    initial.add(file);
    const imports = outputs[file]?.imports ?? [];
    pending.push(...imports.filter(({ kind }) => kind === 'import-statement').map((i) => i.path));
  }
  return initial;
}

const initialScripts = (stats: BuildStats): string[] =>
  [...initialFiles(stats)].filter((file) => file.endsWith('.js'));

/** The compressed size of the scripts of the first download. */
export function measureInitial(stats: BuildStats, read: (file: string) => Uint8Array): number {
  return initialScripts(stats).reduce((total, file) => total + gzipSync(read(file)).byteLength, 0);
}

/** The sources of the first download that should have waited, sorted. */
export function strayInInitial(stats: BuildStats): string[] {
  return initialScripts(stats)
    .flatMap((file) => Object.entries(stats.outputs[file]?.inputs ?? {}))
    .filter(([source, { bytesInOutput }]) => bytesInOutput > 0 && isOnDemand(source))
    .map(([source]) => source)
    .sort();
}

const isOnDemand = (source: string): boolean => ON_DEMAND.some((pattern) => pattern.test(source));

/** The scripts that are only downloaded on demand. */
export function lazyChunks(stats: BuildStats): string[] {
  const initial = initialFiles(stats);
  return Object.keys(stats.outputs).filter((file) => file.endsWith('.js') && !initial.has(file));
}

/** The compressed size of every lazy chunk, largest first. */
export function measureLazyChunks(
  stats: BuildStats,
  read: (file: string) => Uint8Array,
): ChunkSize[] {
  return lazyChunks(stats)
    .map((file) => ({ file, gzipBytes: gzipSync(read(file)).byteLength }))
    .sort((a, b) => b.gzipBytes - a.gzipBytes);
}

export function overBudget(
  chunks: readonly ChunkSize[],
  limit: number = LAZY_CHUNK_LIMIT_BYTES,
): ChunkSize[] {
  return chunks.filter(({ gzipBytes }) => gzipBytes > limit);
}
