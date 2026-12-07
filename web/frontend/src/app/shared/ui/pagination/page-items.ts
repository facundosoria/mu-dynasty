export type PageItem = number | 'gap-start' | 'gap-end';

/** Most entries shown at once: with more pages, the far ones collapse into gaps. */
const SLOTS = 7;

function range(from: number, to: number): number[] {
  return Array.from({ length: Math.max(0, to - from + 1) }, (_, index) => from + index);
}

/** The first, the last and the pages around the current one, always in the same width. */
export function pageItems(page: number, totalPages: number): PageItem[] {
  if (totalPages <= SLOTS) return range(1, totalPages);
  const edge = SLOTS - 2;
  if (page < edge) return [...range(1, edge), 'gap-end', totalPages];
  if (page > totalPages - edge + 1) {
    return [1, 'gap-start', ...range(totalPages - edge + 1, totalPages)];
  }
  return [1, 'gap-start', ...range(page - 1, page + 1), 'gap-end', totalPages];
}
