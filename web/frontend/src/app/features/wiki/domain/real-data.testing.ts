/** The real data of the repository for the specs of the domain. Not part of its public API. */
import { parseWikiData, type ItemSet, type WikiData, type WikiItem } from '@data-access/wiki';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';

/**
 * Reads a file by its path in the repository. It looks upwards from the working directory,
 * which also holds from the sandbox where Stryker copies the project.
 */
export function readRepositoryFile(path: string): Buffer {
  for (let folder = process.cwd(); ; folder = dirname(folder)) {
    const candidate = join(folder, path);
    if (existsSync(candidate)) return readFileSync(candidate);
    if (folder === dirname(folder)) {
      throw new Error(`${path} was not found. In a sparse checkout, add its folder.`);
    }
  }
}

export function readWikiJson(): unknown {
  return JSON.parse(readRepositoryFile('docs/wiki/data/wiki-data.json').toString('utf8'));
}

export const DATA: WikiData = parseWikiData(readWikiJson());

export const ITEMS_BY_ID: ReadonlyMap<string, WikiItem> = new Map(
  DATA.items.map((item) => [item.id, item]),
);

export function itemById(id: string): WikiItem {
  const item = ITEMS_BY_ID.get(id);
  if (!item) throw new Error(`No item ${id}`);
  return item;
}

export function setNamed(name: string): ItemSet {
  const set = DATA.sets.find((candidate) => candidate.name === name);
  if (!set) throw new Error(`No set ${name}`);
  return set;
}
