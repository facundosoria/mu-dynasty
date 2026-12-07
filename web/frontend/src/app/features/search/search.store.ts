import { HttpErrorResponse } from '@angular/common/http';
import { computed, effect, inject, untracked } from '@angular/core';
import {
  ApiError,
  ConnectivityService,
  LoggerService,
  StorageService,
  parseProblem,
  problemMessage,
} from '@core';
import {
  patchState,
  signalStore,
  withComputed,
  withHooks,
  withMethods,
  withState,
} from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import type { Problem, ViewState } from '@shared/util';
import { debounceTime, pipe, tap } from 'rxjs';
import { listGroups, readRecent, remember } from './search-groups';
import { SearchIndexService, type SearchHit } from './search-index.service';

export const SEARCH_DELAY_MS = 80;
const RECENT_KEY = 'search:recent';

export type SearchStatus = 'idle' | 'loading' | 'ready' | 'error';

interface SearchState {
  /** What is in the field. */
  readonly query: string;
  /** The query the results answer: it follows the field after a short pause. */
  readonly searched: string;
  readonly status: SearchStatus;
  readonly problem: Problem | null;
  readonly hits: readonly SearchHit[];
  readonly activeIndex: number;
  readonly recent: readonly SearchHit[];
}

const INITIAL: SearchState = {
  query: '',
  searched: '',
  status: 'idle',
  problem: null,
  hits: [],
  activeIndex: 0,
  recent: [],
};

/** A request that failed, or an answer that is not the index. */
function problemOf(error: unknown): Problem {
  if (error instanceof ApiError) return error.problem;
  const problem = parseProblem(new HttpErrorResponse({ status: 200 }));
  const { title, action } = problemMessage(problem);
  return { ...problem, title, detail: action };
}

export const SearchStore = signalStore(
  withState(INITIAL),
  withComputed((store, online = inject(ConnectivityService).online) => {
    const groups = computed(() =>
      listGroups({
        query: store.searched(),
        answered: store.status() === 'ready',
        hits: store.hits(),
        recent: store.recent(),
      }),
    );
    const options = computed(() => groups().flatMap((group) => group.options));
    const resultCount = computed(() => {
      if (store.status() !== 'ready' || !store.searched().trim()) return null;
      return store.hits().length === 0
        ? 0
        : options().filter(({ hit }) => !hit.id.startsWith('quick:')).length;
    });
    /** The state of the index, for the part of the palette that depends on it. */
    const indexState = computed((): ViewState<true> => {
      const problem = store.problem();
      if (store.status() === 'error' && problem) {
        return !online() || problem.kind === 'network'
          ? { status: 'offline' }
          : { status: 'error', problem };
      }
      // Without a query there is nothing to wait for: the quick accesses are already there.
      if (store.status() !== 'ready' && store.searched().trim()) return { status: 'loading' };
      return { status: 'ready', value: true, refreshing: false };
    });
    return { groups, options, resultCount, indexState };
  }),
  withMethods(
    (
      store,
      index = inject(SearchIndexService),
      storage = inject(StorageService),
      logger = inject(LoggerService),
    ) => {
      const run = (query: string): void => {
        const hits = store.status() === 'ready' ? index.search(query) : [];
        patchState(store, { searched: query, hits, activeIndex: 0 });
      };

      const load = async (): Promise<void> => {
        if (store.status() === 'loading' || store.status() === 'ready') return;
        patchState(store, { status: 'loading', problem: null });
        try {
          await index.load();
          patchState(store, { status: 'ready' });
          run(store.searched());
        } catch (error) {
          logger.error('The search index could not be loaded', { error });
          patchState(store, { status: 'error', problem: problemOf(error) });
        }
      };

      const later = rxMethod<string>(
        pipe(
          debounceTime(SEARCH_DELAY_MS),
          // Whatever was asked for at once in the meantime wins.
          tap(() => {
            if (store.searched() !== store.query()) run(store.query());
          }),
        ),
      );

      const move = (delta: number): void => {
        const count = store.options().length;
        if (count === 0) return;
        patchState(store, { activeIndex: (store.activeIndex() + delta + count) % count });
      };

      const activate = (position: number): void => {
        const last = store.options().length - 1;
        patchState(store, { activeIndex: Math.min(Math.max(position, 0), Math.max(last, 0)) });
      };

      return {
        load,
        move,
        activate,
        first(): void {
          activate(0);
        },
        last(): void {
          activate(store.options().length - 1);
        },
        setQuery(query: string): void {
          patchState(store, { query });
          later(query);
        },
        /** The chosen result, remembered if it came from a search; null if there is none. */
        select(): SearchHit | null {
          // Enter pressed before the pause ended chooses among the results of what is written.
          if (store.searched() !== store.query()) run(store.query());
          const hit = store.options()[store.activeIndex()]?.hit;
          if (!hit) return null;
          if (!hit.id.startsWith('quick:')) {
            const recent = remember(store.recent(), hit);
            storage.set(RECENT_KEY, recent);
            patchState(store, { recent });
          }
          return hit;
        },
      };
    },
  ),
  withHooks({
    onInit(store, storage = inject(StorageService), online = inject(ConnectivityService).online) {
      patchState(store, { recent: readRecent(storage.get<unknown>(RECENT_KEY, [])) });
      void store.load();
      // A failed download is tried again once back online, as every view with data does.
      let wasOnline = untracked(online);
      effect(() => {
        const isOnline = online();
        if (isOnline && !wasOnline) untracked(() => void store.load());
        wasOnline = isOnline;
      });
    },
  }),
);
