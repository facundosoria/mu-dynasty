// Copies the self hosted fonts, Latin subset only, and their licences into public/fonts.
import { copyFileSync, mkdirSync } from 'node:fs';
import { join, resolve } from 'node:path';

interface Family {
  readonly name: string;
  readonly weights: readonly number[];
}

const FAMILIES: readonly Family[] = [
  { name: 'cormorant-unicase', weights: [500, 700] },
  { name: 'josefin-sans', weights: [300, 400, 600] },
];

const frontend = resolve(import.meta.dirname, '..');
const target = join(frontend, 'public/fonts');
mkdirSync(target, { recursive: true });

for (const { name, weights } of FAMILIES) {
  const source = join(frontend, 'node_modules/@fontsource', name);
  for (const weight of weights) {
    const file = `${name}-latin-${String(weight)}-normal.woff2`;
    copyFileSync(join(source, 'files', file), join(target, file));
  }
  copyFileSync(join(source, 'LICENSE'), join(target, `${name}-LICENSE.txt`));
}
console.log(`fonts:copy: copied into ${target}.`);
