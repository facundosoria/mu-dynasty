import {
  Injectable,
  type WritableSignal,
  computed,
  inject,
  linkedSignal,
  untracked,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, type Params, Router } from '@angular/router';

export interface QueryParamCodec<T> {
  parse(raw: string | null): T;
  /** `null` removes the parameter. */
  serialize(value: T): string | null;
}

export const stringCodec: QueryParamCodec<string> = {
  parse: (raw) => raw ?? '',
  serialize: (value) => value || null,
};

/** An integer between two limits; anything else, and the fallback itself, stay out of the URL. */
export function intCodec(min: number, max: number, fallback: number): QueryParamCodec<number> {
  return {
    parse: (raw) => {
      const value = raw !== null && /^-?\d+$/.test(raw) ? Number(raw) : Number.NaN;
      return value >= min && value <= max ? value : fallback;
    },
    serialize: (value) => (value === fallback ? null : String(value)),
  };
}

export function enumCodec<T extends string>(
  values: readonly T[],
  fallback: NoInfer<T>,
): QueryParamCodec<T> {
  return {
    parse: (raw) => values.find((value) => value === raw) ?? fallback,
    serialize: (value) => (value === fallback ? null : value),
  };
}

export const booleanCodec: QueryParamCodec<boolean> = {
  parse: (raw) => raw === 'true',
  serialize: (value) => (value ? 'true' : null),
};

/** Joins the writes of one task into a single navigation, so none overrides another. */
@Injectable({ providedIn: 'root' })
class QueryParamWriter {
  private readonly router = inject(Router);
  private pending: Params = {};
  private scheduled = false;
  /** Grows with every write, to tell whether more arrived during a navigation. */
  private writes = 0;

  write(route: ActivatedRoute, name: string, value: string | null): void {
    this.pending[name] = value;
    this.writes += 1;
    if (this.scheduled) return;
    this.scheduled = true;
    queueMicrotask(() => {
      void this.navigate(route);
    });
  }

  private async navigate(route: ActivatedRoute): Promise<void> {
    this.scheduled = false;
    const sent = this.writes;
    await this.router.navigate([], {
      relativeTo: route,
      queryParams: { ...this.pending },
      queryParamsHandling: 'merge',
      preserveFragment: true,
      replaceUrl: true,
      // The page being read stays where it is: only a parameter of it changed.
      scroll: 'manual',
    });
    // A later write navigates with these parameters too, and clears them when it ends.
    if (sent === this.writes) this.pending = {};
  }
}

/** A signal backed by a query parameter of the current route; writing adds no history. */
export function queryParam<T>(name: string, codec: QueryParamCodec<T>): WritableSignal<T> {
  const route = inject(ActivatedRoute);
  const writer = inject(QueryParamWriter);
  const params = toSignal(route.queryParamMap, { initialValue: route.snapshot.queryParamMap });
  const raw = computed(() => params().get(name));
  const value = linkedSignal(() => codec.parse(raw()));
  const setLocal = value.set.bind(value);

  value.set = (next: T): void => {
    setLocal(next);
    writer.write(route, name, codec.serialize(next));
  };
  value.update = (change: (current: T) => T): void => {
    value.set(change(untracked(value)));
  };
  return value;
}
