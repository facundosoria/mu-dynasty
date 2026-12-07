// Fails when the first download or a lazy chunk of the last browser build is over budget. Runs
// after `npm run build`.
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import {
  INITIAL_LIMIT_BYTES,
  LAZY_CHUNK_LIMIT_BYTES,
  measureInitial,
  measureLazyChunks,
  overBudget,
  strayInInitial,
  type BuildStats,
} from './chunk-budgets';

const dist = resolve(process.argv[2] ?? 'dist/frontend');
const stats = JSON.parse(readFileSync(join(dist, 'browser-stats.json'), 'utf8')) as BuildStats;
const read = (file: string): Uint8Array => readFileSync(join(dist, 'browser', file));
const chunks = measureLazyChunks(stats, read);
const initial = measureInitial(stats, read);
const stray = strayInInitial(stats);
const failures = overBudget(chunks);
const kilobytes = (bytes: number): string => `${(bytes / 1024).toFixed(1)} KB`;

for (const source of stray) {
  console.error(`${source}: should not be in the first download`);
}
console.log(`Initial scripts: ${kilobytes(initial)} gzip of ${kilobytes(INITIAL_LIMIT_BYTES)}.`);
for (const { file, gzipBytes } of failures) {
  console.error(`${file}: ${kilobytes(gzipBytes)} gzip`);
}
console.log(
  `Lazy chunks: ${String(chunks.length)} checked, ${String(failures.length)} over ${kilobytes(LAZY_CHUNK_LIMIT_BYTES)} gzip.`,
);
if (failures.length > 0 || stray.length > 0 || initial > INITIAL_LIMIT_BYTES) {
  process.exitCode = 1;
}
