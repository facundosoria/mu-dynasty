import { computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router } from '@angular/router';
import { intCodec, queryParam } from '@core';
import { WikiDataStore } from '@data-access/wiki';
import { signalStore, withComputed, withMethods, withProps } from '@ngrx/signals';
import { filter, map } from 'rxjs';
import {
  MAX_LEVEL,
  clampLevel,
  compareSet,
  setNumberFromSlug,
  sortSets,
  type ItemSet,
} from '../domain';
import { setPath } from '../shared/wiki-paths';

/** The level the comparator opens at, where the set bonus starts. */
export const COMPARATOR_LEVEL = 10;
/** The set shown when the address names none. */
export const DEFAULT_SET_NAME = 'Dragon';

/** The set of an address: the one its slug numbers, or the default one without a slug. */
export function chosenSet(sets: readonly ItemSet[], slug: string | null): ItemSet | null {
  if (slug === null) return sets.find((set) => set.name === DEFAULT_SET_NAME) ?? sets[0] ?? null;
  const number = setNumberFromSlug(slug);
  return sets.find((set) => set.number === number) ?? null;
}

/** The set being compared and its level. The set is the child route, the level a parameter. */
export const SetComparatorStore = signalStore(
  withProps(() => {
    const route = inject(ActivatedRoute);
    const router = inject(Router);
    const slugNow = (): string | null => route.snapshot.firstChild?.paramMap.get('slug') ?? null;
    return {
      wiki: inject(WikiDataStore),
      router,
      slug: toSignal(
        router.events.pipe(
          filter((event) => event instanceof NavigationEnd),
          map(slugNow),
        ),
        { initialValue: slugNow() },
      ),
      level: queryParam('nivel', intCodec(0, MAX_LEVEL, COMPARATOR_LEVEL)),
    };
  }),
  withComputed(({ wiki, slug, level }) => {
    const sets = computed(() => sortSets(wiki.data()?.sets ?? []));
    // The default is the first of its name in the order of the data, not of the selector.
    const set = computed(() => chosenSet(wiki.data()?.sets ?? [], slug()));
    return {
      sets,
      set,
      comparison: computed(() => {
        const data = wiki.data();
        const chosen = set();
        return data && chosen ? compareSet(data.tables, chosen, wiki.itemsById(), level()) : null;
      }),
    };
  }),
  withMethods((store) => ({
    setLevel(level: number): void {
      store.level.set(clampLevel(level));
    },
    choose(number: number): void {
      const set = store.sets().find((candidate) => candidate.number === number);
      if (set) {
        void store.router.navigate([setPath(set)], { queryParamsHandling: 'preserve' });
      }
    },
  })),
);
