import type { AncientSet, ItemSet, WikiItem } from '@data-access/wiki';
import { slugify } from '@shared/util';

const ITEM_ID_AT_END = /(?:^|-)(\d+-\d+)$/;
const NUMBER_AT_END = /(?:^|-)(\d+)$/;

export function itemSlug(item: WikiItem): string {
  return `${slugify(item.name)}-${item.id}`;
}

export function setSlug(set: ItemSet): string {
  return `${slugify(set.name)}-${String(set.number)}`;
}

export function ancientSlug(set: AncientSet): string {
  return slugify(set.name);
}

/** The id at the end of an item slug. The words before it are decoration. */
export function itemIdFromSlug(slug: string): string | null {
  return ITEM_ID_AT_END.exec(slug)?.[1] ?? null;
}

export function setNumberFromSlug(slug: string): number | null {
  const digits = NUMBER_AT_END.exec(slug)?.[1];
  return digits === undefined ? null : Number(digits);
}
