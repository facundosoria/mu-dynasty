import type { HttpResourceRef } from '@angular/common/http';
import { TransferState, inject, makeStateKey } from '@angular/core';
import { injectIsServer } from '../platform/is-server';

/**
 * For a resource that the browser asks for again: what the server rendered stays on screen
 * as the default value until the new answer arrives, instead of going back to loading.
 */
export function keepServerValue<T>(
  key: string,
  create: (serverValue: T | undefined) => HttpResourceRef<T | undefined>,
): HttpResourceRef<T | undefined> {
  const state = inject(TransferState);
  const stateKey = makeStateKey<T | null>(key);
  const isServer = injectIsServer();
  const resource = create(isServer ? undefined : (state.get(stateKey, null) ?? undefined));
  if (isServer) {
    state.onSerialize(stateKey, () => (resource.hasValue() ? (resource.value() as T) : null));
  }
  return resource;
}
