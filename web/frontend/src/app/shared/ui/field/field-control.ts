import { type Signal, computed, inject } from '@angular/core';
import { Field } from './field';

/** What a control takes from the `mu-field` around it, if there is one. */
export function injectFieldControl(ownInvalid: Signal<boolean>) {
  const field = inject(Field, { optional: true });
  return {
    field,
    id: computed(() => field?.controlId() ?? null),
    describedBy: computed(() => field?.describedBy() ?? null),
    invalid: computed(() => Boolean(field?.error()) || ownInvalid()),
    required: computed(() => field?.required() ?? false),
  };
}
