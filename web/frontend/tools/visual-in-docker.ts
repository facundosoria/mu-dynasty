// Runs `npm run e2e:visual` in the Playwright container of the CI. See README.md.
import { spawnSync } from 'node:child_process';
import { mkdirSync, readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { assertSameVersion, dockerArguments, visualImage, writableFolders } from './visual-docker';

const frontend = resolve(import.meta.dirname, '..');
const repository = resolve(frontend, '../..');

const image = visualImage(readFileSync(join(repository, '.github/workflows/web-ci.yml'), 'utf8'));
assertSameVersion(image, readFileSync(join(frontend, 'package-lock.json'), 'utf8'));
for (const folder of Object.values(writableFolders(repository))) {
  mkdirSync(folder, { recursive: true });
}

const run = spawnSync(
  'docker',
  dockerArguments({ repository, image, testArguments: process.argv.slice(2) }),
  { stdio: 'inherit' },
);
if (run.error) throw run.error;
process.exitCode = run.status ?? 1;
