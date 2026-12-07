import type { AncientSet, AncientSetPiece, WikiItem } from '@data-access/wiki';

/**
 * Group numbers by name, from the `ItemGroups` enum of OpenMU
 * (`OpenMU/src/Persistence/Initialization/Items/ItemGroups.cs`). Its `Weapon` value is left
 * out: it is not a group an item can have.
 */
export const ITEM_GROUP_NUMBERS: Readonly<Partial<Record<string, number>>> = {
  Swords: 0,
  Axes: 1,
  Scepters: 2,
  Spears: 3,
  Bows: 4,
  Staff: 5,
  Shields: 6,
  Helm: 7,
  Armor: 8,
  Pants: 9,
  Gloves: 10,
  Boots: 11,
  Orbs: 12,
  Misc1: 13,
  Misc2: 14,
  Scrolls: 15,
};

export interface AncientPiece extends AncientSetPiece {
  /** Null when the catalog does not have the item: it is shown without a link. */
  readonly item: WikiItem | null;
}

export function resolveAncientPieces(
  ancientSet: AncientSet,
  itemsById: ReadonlyMap<string, WikiItem>,
): AncientPiece[] {
  return ancientSet.items.map((piece) => {
    const group = ITEM_GROUP_NUMBERS[piece.group];
    const item = itemsById.get(`${String(group)}-${String(piece.number)}`);
    return { ...piece, item: item ?? null };
  });
}
