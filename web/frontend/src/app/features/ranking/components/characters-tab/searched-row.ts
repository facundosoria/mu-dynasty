import {
  ElementRef,
  type Signal,
  afterRenderEffect,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Clock } from '@core';

/** How long a searched character stays pointed at, as the ticks of the clock measure it. */
export const HIGHLIGHT_MS = 3000;

interface Pointed {
  readonly name: string;
  /** Since when its row has been on screen; null until it gets there. */
  readonly since: number | null;
}

export interface SearchedRow {
  /** The name to point at, or null. */
  readonly name: Signal<string | null>;
  point(name: string): void;
}

/**
 * The row of a searched character: scrolled to once its list is on screen, and pointed at from
 * then on until the clock says that its time is over. Call it in the injection context of the
 * component that holds the rows, which mark theirs with `data-found`.
 */
export function searchedRow(isListOnScreen: Signal<boolean>): SearchedRow {
  const host = inject<ElementRef<HTMLElement>>(ElementRef);
  const clock = inject(Clock);
  const pointed = signal<Pointed | null>(null);

  afterRenderEffect(() => {
    const target = pointed();
    if (target?.since !== null || !isListOnScreen()) return;
    const marked = [...host.nativeElement.querySelectorAll('[data-found]')];
    // The table and the cards both mark it; only one of them is shown.
    const row = marked.find((element) => element.getClientRects().length > 0) ?? marked[0];
    if (!row) return;
    row.scrollIntoView({ block: 'center' });
    pointed.set({ name: target.name, since: clock.refresh() });
  });

  return {
    name: computed(() => {
      const target = pointed();
      if (!target) return null;
      const isOver = target.since !== null && clock.now() - target.since >= HIGHLIGHT_MS;
      return isOver ? null : target.name;
    }),
    point(name: string): void {
      pointed.set({ name, since: null });
    },
  };
}
