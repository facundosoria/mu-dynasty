import { computed, inject, type Signal, type WritableSignal } from '@angular/core';
import { enumCodec, queryParam, stringCodec } from '@core';
import { WikiDataStore } from '@data-access/wiki';
import { signalStore, withComputed, withMethods, withProps } from '@ngrx/signals';
import {
  CLASS_KEYS,
  catalogTypes,
  filterItems,
  groupItems,
  type CatalogFilters,
  type CatalogFlag,
  type ClassKey,
  type Grouping,
} from '../domain';
import { listCodec, toggled } from './list-codec';

export const CATALOG_FLAGS: readonly CatalogFlag[] = ['level380', 'master', 'sockets', 'noDrop'];

export const GROUPINGS: readonly Grouping[] = [
  'tier',
  'class',
  'type',
  'family',
  'set',
  'group',
  'none',
];

function flip<T>(list: WritableSignal<readonly T[]>, value: T): void {
  list.update((values) => toggled(values, value));
}

/** The filters and the grouping of the catalog; all of it lives in the address. */
export const CatalogStore = signalStore(
  withProps(() => ({
    wiki: inject(WikiDataStore),
    query: queryParam('q', stringCodec),
    classes: queryParam('clase', listCodec(CLASS_KEYS)),
    types: queryParam('tipo', listCodec()),
    flags: queryParam('filtro', listCodec(CATALOG_FLAGS)),
    grouping: queryParam('grupo', enumCodec(GROUPINGS, 'tier')),
  })),
  withComputed(({ wiki, query, classes, types, flags }) => {
    const items = computed(() => wiki.data()?.items ?? []);
    const filters: Signal<CatalogFilters> = computed(() => ({
      query: query(),
      classes: classes(),
      types: types(),
      flags: flags(),
    }));
    return {
      filters,
      total: computed(() => items().length),
      typeOptions: computed(() => catalogTypes(items())),
      visible: computed(() => filterItems(items(), filters())),
      /** How many filters are on, the search included. */
      activeCount: computed(
        () => classes().length + types().length + flags().length + (query().trim() ? 1 : 0),
      ),
    };
  }),
  withComputed(({ wiki, visible, grouping }) => ({
    groups: computed(() => groupItems(visible(), grouping(), wiki.data()?.sets ?? [])),
  })),
  withMethods((store) => ({
    toggleClass(key: ClassKey): void {
      flip(store.classes, key);
    },
    toggleType(type: string): void {
      flip(store.types, type);
    },
    toggleFlag(flag: CatalogFlag): void {
      flip(store.flags, flag);
    },
    setGrouping(grouping: Grouping): void {
      store.grouping.set(grouping);
    },
    setQuery(query: string): void {
      store.query.set(query);
    },
    /** Takes every filter off; the grouping is not a filter. */
    clear(): void {
      store.query.set('');
      store.classes.set([]);
      store.types.set([]);
      store.flags.set([]);
    },
  })),
);
