/** Builds a valid object of a model; every call returns a fresh one. */
export type Factory<T> = (overrides?: Partial<T>) => T;

export function factory<T extends object>(defaults: () => T): Factory<T> {
  return (overrides = {}) => ({ ...defaults(), ...overrides });
}
