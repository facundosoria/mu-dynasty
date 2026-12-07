import type { HttpResourceRef } from '@angular/common/http';
import { type Signal, computed, linkedSignal } from '@angular/core';
import { toViewState } from '@core';
import type { PageMeta } from '@data-access/models';
import type { ViewState } from '@shared/util';

/**
 * Another page or another filter is another request, and its resource starts empty. Meanwhile
 * the table that was there stays, marked as refreshing.
 */
export function keepPrevious<T>(state: Signal<ViewState<T>>): Signal<ViewState<T>> {
  const last = linkedSignal<ViewState<T>, { readonly value: T } | null>({
    source: state,
    computation: (current, previous) => {
      if (current.status === 'ready') return { value: current.value };
      return current.status === 'loading' ? (previous?.value ?? null) : null;
    },
  });
  return computed((): ViewState<T> => {
    const current = state();
    const kept = last();
    return current.status === 'loading' && kept
      ? { status: 'ready', value: kept.value, refreshing: true }
      : current;
  });
}

/** The state of one list of the ranking. Call it in an injection context. */
export function rankingState<T extends PageMeta>(
  resource: HttpResourceRef<T | undefined>,
): Signal<ViewState<T>> {
  return keepPrevious(toViewState(resource, { isEmpty: (page) => page.totalItems === 0 }));
}

/** The rows of the page on screen; none while there is no page. */
export function itemsOf<Row>(state: ViewState<{ readonly items: readonly Row[] }>): readonly Row[] {
  return state.status === 'ready' ? state.value.items : [];
}

/** When the list on screen was calculated. */
export function updatedAtOf(state: ViewState<{ readonly updatedAt: string }>): string | null {
  return state.status === 'ready' ? state.value.updatedAt : null;
}
