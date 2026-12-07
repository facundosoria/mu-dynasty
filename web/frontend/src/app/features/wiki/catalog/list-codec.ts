import type { QueryParamCodec } from '@core';

/**
 * A list in one parameter, separated by commas. With `allowed`, what is not one of those
 * values is dropped, and the rest keeps the order they are listed in.
 */
export function listCodec<T extends string>(
  allowed: readonly T[] | null = null,
): QueryParamCodec<readonly T[]> {
  return {
    parse(raw) {
      const parts = (raw ?? '').split(',').filter(Boolean) as T[];
      return allowed ? allowed.filter((value) => parts.includes(value)) : [...new Set(parts)];
    },
    serialize: (values) => values.join(',') || null,
  };
}

/** The list with the value added, or taken out if it was there. */
export function toggled<T>(values: readonly T[], value: T): readonly T[] {
  return values.includes(value) ? values.filter((other) => other !== value) : [...values, value];
}
