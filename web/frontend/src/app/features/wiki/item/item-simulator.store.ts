import { computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { booleanCodec, intCodec, queryParam } from '@core';
import { WikiDataStore } from '@data-access/wiki';
import { signalStore, withComputed, withMethods, withProps } from '@ngrx/signals';
import { map } from 'rxjs';
import {
  MAX_LEVEL,
  MAX_OPTION,
  clampLevel,
  computeStats,
  iconPath,
  itemIdFromSlug,
  levelTable,
  nextOption,
  normalizeConfig,
  progression,
  setOfItem,
  toggleAncient,
  toggleExcellent,
  type SimulationConfig,
} from '../domain';

/** The item of the page and how it is being looked at; the four choices live in the address. */
export const ItemSimulatorStore = signalStore(
  withProps(() => {
    const route = inject(ActivatedRoute);
    return {
      wiki: inject(WikiDataStore),
      slug: toSignal(route.paramMap.pipe(map((params) => params.get('slug') ?? '')), {
        initialValue: route.snapshot.paramMap.get('slug') ?? '',
      }),
      levelParam: queryParam('nivel', intCodec(0, MAX_LEVEL, 0)),
      excellentParam: queryParam('exc', booleanCodec),
      ancientParam: queryParam('anc', booleanCodec),
      optionParam: queryParam('op', intCodec(0, MAX_OPTION, 0)),
    };
  }),
  withComputed(({ wiki, slug, levelParam, excellentParam, ancientParam, optionParam }) => {
    const config = computed(() =>
      normalizeConfig({
        level: levelParam(),
        excellent: excellentParam(),
        ancient: ancientParam(),
        option: optionParam(),
      }),
    );
    const item = computed(() => wiki.itemsById().get(itemIdFromSlug(slug()) ?? '') ?? null);
    return { config, item };
  }),
  withComputed(({ wiki, config, item }) => {
    /** What a computation over the item gives, or `none` while there is no item. */
    function ofItem<T>(
      compute: (
        data: NonNullable<ReturnType<typeof wiki.data>>,
        found: NonNullable<ReturnType<typeof item>>,
      ) => T,
      none: T,
    ) {
      return computed(() => {
        const data = wiki.data();
        const found = item();
        return data && found ? compute(data, found) : none;
      });
    }
    return {
      stats: ofItem((data, found) => computeStats(data.tables, found, config()), []),
      progression: ofItem((data, found) => progression(data.tables, found, config()), []),
      levelTable: ofItem((data, found) => levelTable(data.tables, found, config()), []),
      iconPath: ofItem((_data, found) => iconPath(found, config()), ''),
      set: ofItem((data, found) => setOfItem(data.sets, found.id) ?? null, null),
    };
  }),
  withMethods((store) => {
    function apply(next: SimulationConfig): void {
      const { level, excellent, ancient, option } = next;
      store.levelParam.set(level);
      store.excellentParam.set(excellent);
      store.ancientParam.set(ancient);
      store.optionParam.set(option);
    }
    function setLevel(level: number): void {
      apply({ ...store.config(), level: clampLevel(level) });
    }
    return {
      setLevel,
      stepLevel(step: 1 | -1): void {
        setLevel(store.config().level + step);
      },
      toggleExcellent(): void {
        apply(toggleExcellent(store.config()));
      },
      toggleAncient(): void {
        apply(toggleAncient(store.config()));
      },
      nextOption(): void {
        apply(nextOption(store.config()));
      },
    };
  }),
);
