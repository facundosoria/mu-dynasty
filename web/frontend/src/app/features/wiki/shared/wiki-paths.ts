import { itemSlug, setSlug, type ItemSet, type WikiItem } from '../domain';

export const WIKI_PATH = '/wiki';
export const SETS_PATH = '/wiki/sets';

export function itemPath(item: WikiItem): string {
  return `${WIKI_PATH}/items/${itemSlug(item)}`;
}

export function setPath(set: ItemSet): string {
  return `${SETS_PATH}/${setSlug(set)}`;
}

/** Where each view of the old wiki, named by its hash, lives now. */
const OLD_HASHES = new Map([
  ['/cat', WIKI_PATH],
  // The old address did not say which item it showed.
  ['/item', WIKI_PATH],
  ['/sets', SETS_PATH],
  ['/anc', `${WIKI_PATH}/ancient`],
  ['/curve', `${WIKI_PATH}/refinamiento`],
]);

/** The new path of a fragment such as `/anc`, or null when it is not one of the old wiki. */
export function pathOfOldHash(fragment: string | null): string | null {
  return OLD_HASHES.get(fragment ?? '') ?? null;
}
