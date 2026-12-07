import { type Signal, computed, effect, inject, untracked } from '@angular/core';
import { LoggerService } from '@core';
import type { ViewState } from '@shared/util';

/**
 * For a block of the home page that is left out when it has nothing to show: whether it is on
 * the page. A request that failed leaves it out too, and is written down. Call it in an
 * injection context.
 */
export function hidesWithoutContent<T>(
  state: Signal<ViewState<T>>,
  message: string,
): Signal<boolean> {
  const logger = inject(LoggerService);
  effect(() => {
    const current = state();
    if (current.status !== 'error' && current.status !== 'offline') return;
    const context =
      current.status === 'error'
        ? { status: current.problem.status, code: current.problem.code }
        : { status: current.status };
    untracked(() => {
      logger.warn(message, context);
    });
  });
  return computed(() => {
    const { status } = state();
    return status === 'loading' || status === 'ready';
  });
}
