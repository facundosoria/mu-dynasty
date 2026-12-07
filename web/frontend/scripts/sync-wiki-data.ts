// Copies the wiki data of the repository into the static files of the site.
import { copyFileSync, existsSync, mkdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';

const frontend = resolve(import.meta.dirname, '..');
const source = resolve(frontend, '../../docs/wiki/data/wiki-data.json');
const target = join(frontend, 'public/wiki/wiki-data.json');

if (!existsSync(source)) {
  console.error(
    `wiki:sync: the wiki data does not exist: ${source}. In a sparse checkout, add docs/wiki/data.`,
  );
  process.exit(1);
}

mkdirSync(dirname(target), { recursive: true });
copyFileSync(source, target);
console.log(`wiki:sync: copied ${source} to ${target}.`);
