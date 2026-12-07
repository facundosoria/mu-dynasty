import type { Resource, ResourceRef } from '@angular/core';
import { effect, inject, untracked } from '@angular/core';
import { Clock } from '../platform/clock';

/**
 * Asks for a resource again every interval. It follows the `Clock`, so it rests while the
 * tab is hidden and catches up as soon as it is seen again. Call it in an injection context.
 */
export function pollWhileVisible(
  resource: Pick<ResourceRef<unknown>, 'reload'> & Pick<Resource<unknown>, 'isLoading'>,
  intervalMs: number,
): void {
  const { now } = inject(Clock);
  let last = untracked(now);
  effect(() => {
    const time = now();
    if (time - last < intervalMs) return;
    last = time;
    untracked(() => resource.reload());
  });
}
